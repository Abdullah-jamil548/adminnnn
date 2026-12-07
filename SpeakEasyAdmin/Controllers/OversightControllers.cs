using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SpeakEasyAdmin.Data;
using SpeakEasyAdmin.Infrastructure;
using SpeakEasyAdmin.Models;
using SpeakEasyAdmin.Services;

namespace SpeakEasyAdmin.Controllers;

/// <summary>Parent–therapist link requests made with a doctor code.</summary>
public class LinksController : AdminControllerBase
{
    public LinksController(AppDbContext db, AuditService audit) : base(db, audit) { }

    public async Task<IActionResult> Index(string? status, string? q, int page = 1)
    {
        var query = Db.TherapistLinks.AsNoTracking().Include(l => l.Therapist).Include(l => l.Child).ThenInclude(c => c!.Parent).AsQueryable();
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(l => l.Status == status);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = $"%{q.Trim()}%";
            query = query.Where(l => EF.Functions.ILike(l.Therapist!.FullName, term) || EF.Functions.ILike(l.Child!.Name, term)
                                     || EF.Functions.ILike(l.Child!.Parent!.FullName, term));
        }
        ViewBag.Status = status;
        ViewBag.Q = q;
        ViewBag.Counts = await Db.TherapistLinks.GroupBy(l => l.Status).Select(g => new { g.Key, C = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.C);
        return View(await query.OrderByDescending(l => l.RequestedAt).ToPagedAsync(page));
    }

    [HttpPost]
    public async Task<IActionResult> End(Guid id, string? note)
    {
        var link = await Db.TherapistLinks.Include(l => l.Therapist).Include(l => l.Child).FirstOrDefaultAsync(l => l.Id == id);
        if (link is null) return NotFound();
        link.Status = "Ended";
        link.Note = string.IsNullOrWhiteSpace(note) ? $"Ended by admin {CurrentEmail}" : note.Trim();
        await Db.SaveChangesAsync();
        await Audit.LogAsync("Ended therapist link", "TherapistLink", id.ToString(), $"{link.Therapist?.FullName} ↔ {link.Child?.Name}");
        Flash("Link ended.", "secondary");
        return BackOr(nameof(Index));
    }
}

public class AppointmentsController : AdminControllerBase
{
    public AppointmentsController(AppDbContext db, AuditService audit) : base(db, audit) { }

    public async Task<IActionResult> Index(string? status, string? when, Guid? therapistId, int page = 1)
    {
        var now = DateTime.UtcNow;
        var query = Db.Appointments.AsNoTracking().Include(a => a.Therapist).Include(a => a.Child).ThenInclude(c => c!.Parent).AsQueryable();
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(a => a.Status == status);
        if (therapistId.HasValue) query = query.Where(a => a.TherapistId == therapistId);
        query = when switch
        {
            "upcoming" => query.Where(a => a.ScheduledAt >= now).OrderBy(a => a.ScheduledAt),
            "past" => query.Where(a => a.ScheduledAt < now).OrderByDescending(a => a.ScheduledAt),
            _ => query.OrderByDescending(a => a.ScheduledAt)
        };
        ViewBag.Status = status;
        ViewBag.When = when;
        ViewBag.TherapistId = therapistId;
        ViewBag.Therapists = await Db.Therapists.AsNoTracking().Where(t => t.Status == "Approved").OrderBy(t => t.FullName)
            .Select(t => new IdName(t.Id, t.FullName)).ToListAsync();
        return View(await query.ToPagedAsync(page, 20));
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(Guid id)
    {
        var a = await Db.Appointments.Include(x => x.Therapist).Include(x => x.Child).FirstOrDefaultAsync(x => x.Id == id);
        if (a is null) return NotFound();
        if (a.Status != "Scheduled")
        {
            Flash("Only scheduled appointments can be cancelled.", "warning");
            return BackOr(nameof(Index));
        }
        a.Status = "Cancelled";
        await Db.SaveChangesAsync();
        await Audit.LogAsync("Cancelled appointment", "Appointment", id.ToString(),
            $"{a.Therapist?.FullName} with {a.Child?.Name} on {Ui.Pkt(a.ScheduledAt)}");
        Flash("Appointment cancelled.", "secondary");
        return BackOr(nameof(Index));
    }
}

public class RatingsController : AdminControllerBase
{
    public RatingsController(AppDbContext db, AuditService audit) : base(db, audit) { }

    public async Task<IActionResult> Index(Guid? therapistId, int? stars, string? visibility, int page = 1)
    {
        var query = Db.TherapistRatings.AsNoTracking().Include(r => r.Therapist).Include(r => r.Parent).AsQueryable();
        if (therapistId.HasValue) query = query.Where(r => r.TherapistId == therapistId);
        if (stars.HasValue) query = query.Where(r => r.Rating == stars);
        if (visibility == "hidden") query = query.Where(r => r.IsHidden);
        if (visibility == "visible") query = query.Where(r => !r.IsHidden);

        ViewBag.TherapistId = therapistId;
        ViewBag.Stars = stars;
        ViewBag.Visibility = visibility;
        ViewBag.Therapists = await Db.Therapists.AsNoTracking().OrderBy(t => t.FullName).Select(t => new IdName(t.Id, t.FullName)).ToListAsync();
        ViewBag.Distribution = await Db.TherapistRatings.Where(r => !r.IsHidden && (therapistId == null || r.TherapistId == therapistId))
            .GroupBy(r => r.Rating).Select(g => new { g.Key, C = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.C);
        return View(await query.OrderByDescending(r => r.CreatedAt).ToPagedAsync(page));
    }

    [HttpPost]
    public async Task<IActionResult> SetHidden(Guid id, bool hidden)
    {
        var r = await Db.TherapistRatings.Include(x => x.Therapist).FirstOrDefaultAsync(x => x.Id == id);
        if (r is null) return NotFound();
        r.IsHidden = hidden;
        await Db.SaveChangesAsync();

        // Keep the therapist's public rating in line with visible reviews only.
        if (r.Therapist is not null)
        {
            var avg = await Db.TherapistRatings.Where(x => x.TherapistId == r.TherapistId && !x.IsHidden).AverageAsync(x => (decimal?)x.Rating);
            r.Therapist.Rating = avg.HasValue ? Math.Round(avg.Value, 2) : null;
            await Db.SaveChangesAsync();
        }
        await Audit.LogAsync(hidden ? "Hid review" : "Restored review", "TherapistRating", id.ToString(),
            $"{r.Rating}★ for {r.Therapist?.FullName}: {r.Review}");
        Flash(hidden ? "Review hidden from the apps." : "Review visible again.", hidden ? "secondary" : "success");
        return BackOr(nameof(Index));
    }
}
public record IdName(Guid Id, string FullName);
