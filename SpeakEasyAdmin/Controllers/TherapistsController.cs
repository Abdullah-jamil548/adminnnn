using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SpeakEasyAdmin.Data;
using SpeakEasyAdmin.Infrastructure;
using SpeakEasyAdmin.Models;
using SpeakEasyAdmin.Services;

namespace SpeakEasyAdmin.Controllers;

public class TherapistsController : AdminControllerBase
{
    private readonly SpeakEasyApiClient _api;

    public TherapistsController(AppDbContext db, AuditService audit, SpeakEasyApiClient api) : base(db, audit)
        => _api = api;

    public async Task<IActionResult> Index(string? q, string? status, string? city, int page = 1)
    {
        var query = Db.Therapists.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = $"%{q.Trim()}%";
            query = query.Where(t => EF.Functions.ILike(t.FullName, term) || EF.Functions.ILike(t.Email, term)
                                     || EF.Functions.ILike(t.DoctorCode, term) || (t.Specialization != null && EF.Functions.ILike(t.Specialization, term)));
        }
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(t => t.Status == status);
        if (!string.IsNullOrWhiteSpace(city)) query = query.Where(t => t.City == city);

        var vm = new TherapistListViewModel
        {
            Q = q, Status = status, City = city,
            Cities = await Db.Therapists.Where(t => t.City != null).Select(t => t.City!).Distinct().OrderBy(c => c).ToListAsync(),
            Counts = await Db.Therapists.GroupBy(t => t.Status).Select(g => new { g.Key, C = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.C),
            Result = await query.OrderBy(t => t.FullName).ToPagedAsync(page)
        };
        return View(vm);
    }

    public async Task<IActionResult> Applications()
    {
        var list = await Db.Therapists.AsNoTracking()
            .Where(t => t.Status == "Pending")
            .OrderBy(t => t.AppliedAt)
            .ToListAsync();
        return View(list);
    }

    public async Task<IActionResult> Details(Guid id)
    {
        var t = await Db.Therapists.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (t is null) return NotFound();

        var vm = new TherapistDetailsViewModel
        {
            Therapist = t,
            ActiveLinks = await Db.TherapistLinks.CountAsync(l => l.TherapistId == id && l.Status == "Accepted"),
            AppointmentCount = await Db.Appointments.CountAsync(a => a.TherapistId == id),
            UpcomingAppointments = await Db.Appointments.AsNoTracking().Include(a => a.Child)
                .Where(a => a.TherapistId == id && a.ScheduledAt >= DateTime.UtcNow)
                .OrderBy(a => a.ScheduledAt).Take(5).ToListAsync(),
            Reviews = await Db.TherapistRatings.AsNoTracking().Include(r => r.Parent)
                .Where(r => r.TherapistId == id).OrderByDescending(r => r.CreatedAt).Take(5).ToListAsync(),
            History = await Db.AuditLogs.AsNoTracking()
                .Where(l => l.Entity == "Therapist" && l.EntityId == id.ToString())
                .OrderByDescending(l => l.CreatedAt).Take(10).ToListAsync()
        };
        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> Approve(Guid id)
    {
        var t = await Db.Therapists.FindAsync(id);
        if (t is null) return NotFound();
        t.Status = "Approved";
        t.RejectionReason = null;
        t.InfoRequest = null;
        t.ReviewedAt = DateTime.UtcNow;
        t.ReviewedBy = CurrentEmail;
        await Db.SaveChangesAsync();
        await Audit.LogAsync("Approved therapist", "Therapist", id.ToString(), t.FullName);
        var notified = await _api.NotifyTherapistApprovedAsync(id);
        Flash($"{t.FullName} approved." + (notified ? "" : " (App notification could not be sent.)"));
        return BackOr(nameof(Applications));
    }

    [HttpPost]
    public async Task<IActionResult> Reject(Guid id, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            Flash("Please give a reason for rejection.", "danger");
            return BackOr(nameof(Details), new { id });
        }
        var t = await Db.Therapists.FindAsync(id);
        if (t is null) return NotFound();
        t.Status = "Rejected";
        t.RejectionReason = reason.Trim();
        t.ReviewedAt = DateTime.UtcNow;
        t.ReviewedBy = CurrentEmail;
        await Db.SaveChangesAsync();
        await Audit.LogAsync("Rejected therapist", "Therapist", id.ToString(), $"{t.FullName}: {t.RejectionReason}");
        await _api.NotifyTherapistRejectedAsync(id, t.RejectionReason);
        Flash($"{t.FullName} rejected.", "secondary");
        return BackOr(nameof(Applications));
    }

    [HttpPost]
    public async Task<IActionResult> RequestInfo(Guid id, string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            Flash("Please write what information is needed.", "danger");
            return BackOr(nameof(Details), new { id });
        }
        var t = await Db.Therapists.FindAsync(id);
        if (t is null) return NotFound();
        t.InfoRequest = message.Trim();
        await Db.SaveChangesAsync();
        await Audit.LogAsync("Requested more info", "Therapist", id.ToString(), $"{t.FullName}: {t.InfoRequest}");
        Flash("Information request saved.");
        return BackOr(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> SetStatus(Guid id, string status)
    {
        if (status is not ("Suspended" or "Approved")) return BadRequest();
        var t = await Db.Therapists.FindAsync(id);
        if (t is null) return NotFound();
        t.Status = status;
        await Db.SaveChangesAsync();
        var verb = status == "Suspended" ? "Suspended" : "Reactivated";
        await Audit.LogAsync($"{verb} therapist", "Therapist", id.ToString(), t.FullName);
        if (status == "Suspended") await _api.NotifyUserSuspendedAsync("therapists", id);
        Flash($"{t.FullName} {verb.ToLower()}.", status == "Suspended" ? "warning" : "success");
        return BackOr(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> RegenerateCode(Guid id)
    {
        var t = await Db.Therapists.FindAsync(id);
        if (t is null) return NotFound();
        var old = t.DoctorCode;
        t.DoctorCode = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(4)).ToLowerInvariant();
        await Db.SaveChangesAsync();
        await Audit.LogAsync("Regenerated doctor code", "Therapist", id.ToString(), $"{t.FullName}: {old} → {t.DoctorCode}");
        Flash($"New doctor code: {t.DoctorCode}");
        return RedirectToAction(nameof(Details), new { id });
    }
}

public class TherapistListViewModel
{
    public string? Q { get; set; }
    public string? Status { get; set; }
    public string? City { get; set; }
    public List<string> Cities { get; set; } = new();
    public Dictionary<string, int> Counts { get; set; } = new();
    public PagedResult<Therapist> Result { get; set; } = new();
    public int Count(string s) => Counts.TryGetValue(s, out var c) ? c : 0;
}

public class TherapistDetailsViewModel
{
    public Therapist Therapist { get; set; } = null!;
    public int ActiveLinks { get; set; }
    public int AppointmentCount { get; set; }
    public List<Appointment> UpcomingAppointments { get; set; } = new();
    public List<TherapistRating> Reviews { get; set; } = new();
    public List<AuditLog> History { get; set; } = new();
}
