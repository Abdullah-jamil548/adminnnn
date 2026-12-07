using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SpeakEasyAdmin.Data;
using SpeakEasyAdmin.Infrastructure;
using SpeakEasyAdmin.Models;
using SpeakEasyAdmin.Services;

namespace SpeakEasyAdmin.Controllers;

[Authorize(Policy = "ContentRoles")]
public class ContentReviewController : AdminControllerBase
{
    private readonly SpeakEasyApiClient _api;

    public ContentReviewController(AppDbContext db, AuditService audit, SpeakEasyApiClient api) : base(db, audit)
        => _api = api;

    public async Task<IActionResult> Index()
    {
        var items = await Db.ContentItems.AsNoTracking().Include(c => c.Sound)
            .Where(c => c.Status == "InReview")
            .OrderBy(c => c.UpdatedAt)
            .ToListAsync();
        ViewBag.RecentDecisions = await Db.ContentReviews.AsNoTracking().Include(r => r.ContentItem)
            .OrderByDescending(r => r.CreatedAt).Take(10).ToListAsync();
        return View(items);
    }

    [HttpPost]
    public async Task<IActionResult> Publish(Guid id, string? comment)
    {
        var item = await Db.ContentItems.FindAsync(id);
        if (item is null) return NotFound();
        if (item.Status != "InReview")
        {
            Flash("Only items in review can be published.", "warning");
            return RedirectToAction(nameof(Index));
        }
        item.Status = "Published";
        item.UpdatedAt = DateTime.UtcNow;
        Db.ContentReviews.Add(new ContentReview { ContentItemId = id, Reviewer = CurrentEmail, Action = "Approved", Comment = comment });
        await Db.SaveChangesAsync();
        await Audit.LogAsync("Published content", "ContentItem", id.ToString(), $"{item.TextUr} (v{item.Version})");
        await _api.NotifyContentPublishedAsync(id);
        Flash("Content published to the Parent app.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> RequestChanges(Guid id, string comment)
    {
        if (string.IsNullOrWhiteSpace(comment))
        {
            Flash("Please write what needs to change.", "danger");
            return RedirectToAction(nameof(Index));
        }
        var item = await Db.ContentItems.FindAsync(id);
        if (item is null) return NotFound();
        item.Status = "Draft";
        item.UpdatedAt = DateTime.UtcNow;
        Db.ContentReviews.Add(new ContentReview { ContentItemId = id, Reviewer = CurrentEmail, Action = "ChangesRequested", Comment = comment.Trim() });
        await Db.SaveChangesAsync();
        await Audit.LogAsync("Requested content changes", "ContentItem", id.ToString(), $"{item.TextUr}: {comment.Trim()}");
        Flash("Sent back to draft with your comments.", "secondary");
        return RedirectToAction(nameof(Index));
    }
}
