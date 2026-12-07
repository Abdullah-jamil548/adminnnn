using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SpeakEasyAdmin.Data;
using SpeakEasyAdmin.Infrastructure;
using SpeakEasyAdmin.Models;
using SpeakEasyAdmin.Services;

namespace SpeakEasyAdmin.Controllers;

[Authorize(Policy = "SupportRoles")]
public class DailyTipsController : AdminControllerBase
{
    public DailyTipsController(AppDbContext db, AuditService audit) : base(db, audit) { }

    public async Task<IActionResult> Index(int page = 1)
    {
        var paged = await Db.DailyTips.AsNoTracking()
            .OrderByDescending(t => t.TipDate == null).ThenByDescending(t => t.TipDate).ThenByDescending(t => t.CreatedAt)
            .ToPagedAsync(page);
        return View(paged);
    }

    public IActionResult Create() => View("Edit", new TipForm { TipDate = DateTime.UtcNow.AddHours(5).Date.AddDays(1), IsActive = true });

    public async Task<IActionResult> Edit(Guid id)
    {
        var t = await Db.DailyTips.FindAsync(id);
        if (t is null) return NotFound();
        return View(new TipForm { Id = t.Id, TitleUr = t.TitleUr, BodyUr = t.BodyUr, TipDate = t.TipDate, IsActive = t.IsActive });
    }

    [HttpPost]
    public async Task<IActionResult> Save(TipForm form)
    {
        if (!ModelState.IsValid) return View("Edit", form);
        DailyTip tip;
        if (form.Id is Guid id)
            tip = await Db.DailyTips.FindAsync(id) ?? throw new InvalidOperationException("Tip not found");
        else
        {
            tip = new DailyTip();
            Db.DailyTips.Add(tip);
        }
        tip.TitleUr = form.TitleUr.Trim();
        tip.BodyUr = form.BodyUr.Trim();
        tip.TipDate = form.TipDate.HasValue ? DateTime.SpecifyKind(form.TipDate.Value.Date, DateTimeKind.Unspecified) : null;
        tip.IsActive = form.IsActive;
        await Db.SaveChangesAsync();
        await Audit.LogAsync(form.Id is null ? "Created daily tip" : "Edited daily tip", "DailyTip", tip.Id.ToString(), tip.TitleUr);
        Flash("Tip saved.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Toggle(Guid id)
    {
        var t = await Db.DailyTips.FindAsync(id);
        if (t is null) return NotFound();
        t.IsActive = !t.IsActive;
        await Db.SaveChangesAsync();
        await Audit.LogAsync(t.IsActive ? "Activated daily tip" : "Deactivated daily tip", "DailyTip", id.ToString(), t.TitleUr);
        Flash(t.IsActive ? "Tip activated." : "Tip deactivated.", "secondary");
        return BackOr(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(Guid id)
    {
        var t = await Db.DailyTips.FindAsync(id);
        if (t is null) return NotFound();
        Db.DailyTips.Remove(t);
        await Db.SaveChangesAsync();
        await Audit.LogAsync("Deleted daily tip", "DailyTip", id.ToString(), t.TitleUr);
        Flash("Tip deleted.", "secondary");
        return RedirectToAction(nameof(Index));
    }
}

public class TipForm
{
    public Guid? Id { get; set; }
    [Required, Display(Name = "Title (Urdu)")] public string TitleUr { get; set; } = "";
    [Required, Display(Name = "Tip (Urdu)")] public string BodyUr { get; set; } = "";
    [DataType(DataType.Date), Display(Name = "Show on date")] public DateTime? TipDate { get; set; }
    [Display(Name = "Active")] public bool IsActive { get; set; } = true;
}

/// <summary>
/// Announcements to app users. The record is stored here; actual push delivery is done by
/// the mobile backend, which reads the announcements table.
/// </summary>
[Authorize(Policy = "SupportRoles")]
public class NotificationsController : AdminControllerBase
{
    public NotificationsController(AppDbContext db, AuditService audit) : base(db, audit) { }

    public async Task<IActionResult> Index(int page = 1)
    {
        ViewBag.Reach = new Dictionary<string, int>
        {
            ["All"] = await Reach("All"),
            ["Parents"] = await Reach("Parents"),
            ["Therapists"] = await Reach("Therapists")
        };
        return View(await Db.Announcements.AsNoTracking().OrderByDescending(a => a.SentAt).ToPagedAsync(page));
    }

    [HttpPost]
    public async Task<IActionResult> Send(string title, string body, string audience)
    {
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(body) || audience is not ("All" or "Parents" or "Therapists"))
        {
            Flash("Title, message and audience are required.", "danger");
            return RedirectToAction(nameof(Index));
        }
        var a = new Announcement
        {
            Title = title.Trim(), Body = body.Trim(), Audience = audience,
            RecipientCount = await Reach(audience), SentBy = CurrentEmail, SentAt = DateTime.UtcNow
        };
        Db.Announcements.Add(a);
        await Db.SaveChangesAsync();
        await Audit.LogAsync("Sent announcement", "Announcement", a.Id.ToString(), $"{a.Title} → {a.Audience} ({a.RecipientCount})");
        Flash($"Announcement queued for {a.RecipientCount} recipient(s).");
        return RedirectToAction(nameof(Index));
    }

    private async Task<int> Reach(string audience)
    {
        var parents = audience is "All" or "Parents" ? await Db.Parents.CountAsync(p => p.Status == "Active") : 0;
        var therapists = audience is "All" or "Therapists" ? await Db.Therapists.CountAsync(t => t.Status == "Approved") : 0;
        return parents + therapists;
    }
}

[Authorize(Policy = "SupportRoles")]
public class SupportController : AdminControllerBase
{
    public SupportController(AppDbContext db, AuditService audit) : base(db, audit) { }

    public async Task<IActionResult> Index(string? status = "Open", string? q = null, bool mine = false, int page = 1)
    {
        var query = Db.SupportMessages.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(status) && status != "All") query = query.Where(s => s.Status == status);
        if (mine) query = query.Where(s => s.AssignedTo == CurrentEmail);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = $"%{q.Trim()}%";
            query = query.Where(s => EF.Functions.ILike(s.Subject, term) || EF.Functions.ILike(s.ParentName, term)
                                     || EF.Functions.ILike(s.ParentEmail, term) || EF.Functions.ILike(s.Message, term));
        }
        ViewBag.Status = status;
        ViewBag.Q = q;
        ViewBag.Mine = mine;
        ViewBag.Counts = await Db.SupportMessages.GroupBy(s => s.Status).Select(g => new { g.Key, C = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.C);
        return View(await query.OrderBy(s => s.Status == "Resolved" ? 1 : 0).ThenByDescending(s => s.CreatedAt).ToPagedAsync(page));
    }

    public async Task<IActionResult> Details(Guid id)
    {
        var m = await Db.SupportMessages.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (m is null) return NotFound();
        ViewBag.Parent = await Db.Parents.AsNoTracking().FirstOrDefaultAsync(p => p.Email == m.ParentEmail);
        ViewBag.Others = await Db.SupportMessages.AsNoTracking().Where(x => x.ParentEmail == m.ParentEmail && x.Id != id)
            .OrderByDescending(x => x.CreatedAt).Take(5).ToListAsync();
        return View(m);
    }

    [HttpPost]
    public async Task<IActionResult> Assign(Guid id)
    {
        var m = await Db.SupportMessages.FindAsync(id);
        if (m is null) return NotFound();
        m.AssignedTo = CurrentEmail;
        if (m.Status == "Open") m.Status = "InProgress";
        await Db.SaveChangesAsync();
        await Audit.LogAsync("Took support ticket", "SupportMessage", id.ToString(), m.Subject);
        Flash("Ticket assigned to you.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Reply(Guid id, string reply, bool resolve = false)
    {
        if (string.IsNullOrWhiteSpace(reply))
        {
            Flash("Reply cannot be empty.", "danger");
            return RedirectToAction(nameof(Details), new { id });
        }
        var m = await Db.SupportMessages.FindAsync(id);
        if (m is null) return NotFound();
        m.Reply = reply.Trim();
        m.AssignedTo ??= CurrentEmail;
        m.Status = resolve ? "Resolved" : "InProgress";
        m.ResolvedAt = resolve ? DateTime.UtcNow : null;
        await Db.SaveChangesAsync();
        await Audit.LogAsync(resolve ? "Replied and resolved ticket" : "Replied to ticket", "SupportMessage", id.ToString(), m.Subject);
        Flash(resolve ? "Reply saved and ticket resolved." : "Reply saved.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> SetStatus(Guid id, string status)
    {
        if (status is not ("Open" or "InProgress" or "Resolved")) return BadRequest();
        var m = await Db.SupportMessages.FindAsync(id);
        if (m is null) return NotFound();
        m.Status = status;
        m.ResolvedAt = status == "Resolved" ? DateTime.UtcNow : null;
        await Db.SaveChangesAsync();
        await Audit.LogAsync($"Marked ticket {status}", "SupportMessage", id.ToString(), m.Subject);
        Flash($"Ticket marked {status}.");
        return RedirectToAction(nameof(Details), new { id });
    }
}
