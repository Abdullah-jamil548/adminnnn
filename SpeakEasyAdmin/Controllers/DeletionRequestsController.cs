using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SpeakEasyAdmin.Data;
using SpeakEasyAdmin.Infrastructure;
using SpeakEasyAdmin.Models;
using SpeakEasyAdmin.Services;

namespace SpeakEasyAdmin.Controllers;

public class DeletionRequestsController : AdminControllerBase
{
    public DeletionRequestsController(AppDbContext db, AuditService audit) : base(db, audit) { }

    public async Task<IActionResult> Index(string? status = "Pending", int page = 1)
    {
        var query = Db.DeletionRequests.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(status) && status != "All") query = query.Where(d => d.Status == status);

        var paged = await query.OrderBy(d => d.Status == "Pending" ? 0 : 1).ThenByDescending(d => d.RequestedAt)
            .Select(d => new DeletionRow(d,
                d.Parent != null ? d.Parent.FullName : null,
                d.Parent != null ? d.Parent.Email : null,
                Db.Children.Count(c => c.ParentId == d.ParentId)))
            .ToPagedAsync(page);

        ViewBag.Status = status;
        ViewBag.PendingCount = await Db.DeletionRequests.CountAsync(d => d.Status == "Pending");
        return View(paged);
    }

    /// <summary>
    /// Approving permanently deletes the parent account. Children, practice history,
    /// links, appointments and ratings are removed by the database's ON DELETE CASCADE.
    /// The request row itself cascades too, so the decision is kept in the audit log.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Approve(Guid id)
    {
        var req = await Db.DeletionRequests.Include(d => d.Parent).FirstOrDefaultAsync(d => d.Id == id);
        if (req is null) return NotFound();
        if (req.Status != "Pending")
        {
            Flash("This request was already processed.", "warning");
            return RedirectToAction(nameof(Index));
        }

        var parent = req.Parent;
        var name = parent?.FullName ?? "(unknown)";
        var email = parent?.Email ?? "";
        var childCount = parent is null ? 0 : await Db.Children.CountAsync(c => c.ParentId == parent.Id);

        if (parent is not null)
        {
            Db.Parents.Remove(parent);
            await Db.SaveChangesAsync();
        }
        await Audit.LogAsync("Deleted parent account (GDPR request)", "Parent", req.ParentId.ToString(),
            $"{name} <{email}>, {childCount} child profile(s) and all practice data removed. Reason: {req.Reason ?? "—"}");
        Flash($"Account of {name} and all related data permanently deleted.", "warning");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Reject(Guid id, string? note)
    {
        var req = await Db.DeletionRequests.Include(d => d.Parent).FirstOrDefaultAsync(d => d.Id == id);
        if (req is null) return NotFound();
        req.Status = "Rejected";
        req.ProcessedBy = CurrentEmail;
        req.ProcessedAt = DateTime.UtcNow;
        await Db.SaveChangesAsync();
        await Audit.LogAsync("Rejected deletion request", "DeletionRequest", id.ToString(),
            $"{req.Parent?.FullName}: {note ?? "no note"}");
        Flash("Deletion request rejected.", "secondary");
        return RedirectToAction(nameof(Index));
    }
}

public record DeletionRow(DeletionRequest Request, string? ParentName, string? ParentEmail, int ChildCount);
