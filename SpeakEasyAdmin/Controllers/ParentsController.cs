using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SpeakEasyAdmin.Data;
using SpeakEasyAdmin.Infrastructure;
using SpeakEasyAdmin.Models;
using SpeakEasyAdmin.Services;

namespace SpeakEasyAdmin.Controllers;

public class ParentsController : AdminControllerBase
{
    private readonly SpeakEasyApiClient _api;

    public ParentsController(AppDbContext db, AuditService audit, SpeakEasyApiClient api) : base(db, audit)
        => _api = api;

    public async Task<IActionResult> Index(string? q, string? status, int page = 1)
    {
        var query = Db.Parents.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = $"%{q.Trim()}%";
            query = query.Where(p => EF.Functions.ILike(p.FullName, term) || EF.Functions.ILike(p.Email, term)
                                     || (p.Phone != null && EF.Functions.ILike(p.Phone, term))
                                     || Db.Children.Any(c => c.ParentId == p.Id && EF.Functions.ILike(c.Name, term)));
        }
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(p => p.Status == status);

        var paged = await query.OrderByDescending(p => p.CreatedAt)
            .Select(p => new ParentRow(p, Db.Children.Count(c => c.ParentId == p.Id)))
            .ToPagedAsync(page);

        return View(new ParentListViewModel { Q = q, Status = status, Result = paged });
    }

    public async Task<IActionResult> Details(Guid id)
    {
        var parent = await Db.Parents.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
        if (parent is null) return NotFound();

        var children = await Db.Children.AsNoTracking().Where(c => c.ParentId == id).OrderBy(c => c.Name).ToListAsync();
        var childIds = children.Select(c => c.Id).ToList();

        var stats = await Db.PracticeAttempts.Where(a => childIds.Contains(a.ChildId))
            .GroupBy(a => a.ChildId)
            .Select(g => new { g.Key, Count = g.Count(), Avg = g.Average(x => x.Accuracy), Last = g.Max(x => x.CreatedAt), MaxLevel = g.Max(x => x.Level) })
            .ToDictionaryAsync(x => x.Key);

        var links = await Db.TherapistLinks.AsNoTracking().Include(l => l.Therapist)
            .Where(l => childIds.Contains(l.ChildId)).ToListAsync();

        var vm = new ParentDetailsViewModel
        {
            Parent = parent,
            Children = children.Select(c =>
            {
                stats.TryGetValue(c.Id, out var s);
                return new ChildSummary(c, s?.Count ?? 0, s is null ? null : Math.Round(s.Avg, 1), s?.Last, s?.MaxLevel,
                    links.Where(l => l.ChildId == c.Id).ToList());
            }).ToList(),
            DeletionRequests = await Db.DeletionRequests.AsNoTracking().Where(d => d.ParentId == id)
                .OrderByDescending(d => d.RequestedAt).ToListAsync()
        };
        return View(vm);
    }

    public async Task<IActionResult> Child(Guid id)
    {
        var child = await Db.Children.AsNoTracking().Include(c => c.Parent).FirstOrDefaultAsync(c => c.Id == id);
        if (child is null) return NotFound();

        var attempts = await Db.PracticeAttempts.AsNoTracking().Include(a => a.Sound)
            .Where(a => a.ChildId == id).OrderByDescending(a => a.CreatedAt).ToListAsync();

        var vm = new ChildDetailsViewModel
        {
            Child = child,
            RecentAttempts = attempts.Take(20).ToList(),
            BySound = attempts.GroupBy(a => a.Sound?.Letter ?? "?")
                .Select(g => new SoundProgress(g.Key, g.Count(), Math.Round(g.Average(x => x.Accuracy), 1), g.Max(x => x.Level), g.Count(x => x.Passed)))
                .OrderBy(s => s.Letter).ToList(),
            Links = await Db.TherapistLinks.AsNoTracking().Include(l => l.Therapist).Where(l => l.ChildId == id).ToListAsync(),
            Appointments = await Db.Appointments.AsNoTracking().Include(a => a.Therapist).Where(a => a.ChildId == id)
                .OrderByDescending(a => a.ScheduledAt).Take(10).ToListAsync()
        };
        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> SetStatus(Guid id, string status)
    {
        if (status is not ("Active" or "Suspended")) return BadRequest();
        var p = await Db.Parents.FindAsync(id);
        if (p is null) return NotFound();
        p.Status = status;
        await Db.SaveChangesAsync();
        var verb = status == "Suspended" ? "Suspended" : "Reactivated";
        await Audit.LogAsync($"{verb} parent", "Parent", id.ToString(), p.FullName);
        if (status == "Suspended") await _api.NotifyUserSuspendedAsync("parents", id);
        Flash($"{p.FullName} {verb.ToLower()}.", status == "Suspended" ? "warning" : "success");
        return BackOr(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> SetChildStatus(Guid id, string status)
    {
        if (status is not ("Active" or "Suspended")) return BadRequest();
        var c = await Db.Children.FindAsync(id);
        if (c is null) return NotFound();
        c.Status = status;
        await Db.SaveChangesAsync();
        await Audit.LogAsync(status == "Suspended" ? "Suspended child profile" : "Reactivated child profile", "Child", id.ToString(), c.Name);
        Flash($"{c.Name}'s profile is now {status.ToLower()}.");
        return BackOr(nameof(Child), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Verify(Guid id)
    {
        var p = await Db.Parents.FindAsync(id);
        if (p is null) return NotFound();
        p.IsVerified = true;
        await Db.SaveChangesAsync();
        await Audit.LogAsync("Manually verified parent", "Parent", id.ToString(), p.FullName);
        Flash($"{p.FullName} marked as verified.");
        return BackOr(nameof(Details), new { id });
    }
}

public record ParentRow(Parent Parent, int ChildCount);
public record ChildSummary(Child Child, int Attempts, decimal? AvgAccuracy, DateTime? LastPractice, int? MaxLevel, List<TherapistLink> Links);
public record SoundProgress(string Letter, int Attempts, decimal AvgAccuracy, int MaxLevel, int Passed);

public class ParentListViewModel
{
    public string? Q { get; set; }
    public string? Status { get; set; }
    public PagedResult<ParentRow> Result { get; set; } = new();
}

public class ParentDetailsViewModel
{
    public Parent Parent { get; set; } = null!;
    public List<ChildSummary> Children { get; set; } = new();
    public List<DeletionRequest> DeletionRequests { get; set; } = new();
}

public class ChildDetailsViewModel
{
    public Child Child { get; set; } = null!;
    public List<PracticeAttempt> RecentAttempts { get; set; } = new();
    public List<SoundProgress> BySound { get; set; } = new();
    public List<TherapistLink> Links { get; set; } = new();
    public List<Appointment> Appointments { get; set; } = new();
}
