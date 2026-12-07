using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SpeakEasyAdmin.Data;
using SpeakEasyAdmin.Infrastructure;
using SpeakEasyAdmin.Models;
using SpeakEasyAdmin.Services;

namespace SpeakEasyAdmin.Controllers;

[Authorize(Policy = "ContentRoles")]
public class ContentItemsController : AdminControllerBase
{
    public ContentItemsController(AppDbContext db, AuditService audit) : base(db, audit) { }

    public async Task<IActionResult> Index(Guid? soundId, int? level, string? status, string? q, int page = 1)
    {
        var query = Db.ContentItems.AsNoTracking().Include(c => c.Sound).AsQueryable();
        if (soundId.HasValue) query = query.Where(c => c.SoundId == soundId);
        if (level.HasValue) query = query.Where(c => c.Level == level);
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(c => c.Status == status);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = $"%{q.Trim()}%";
            query = query.Where(c => EF.Functions.ILike(c.TextUr, term) || (c.Transliteration != null && EF.Functions.ILike(c.Transliteration, term)));
        }

        var vm = new ContentListViewModel
        {
            SoundId = soundId, Level = level, Status = status, Q = q,
            Sounds = await SoundOptions(),
            Result = await query.OrderBy(c => c.Sound!.SortOrder).ThenBy(c => c.Level).ThenByDescending(c => c.UpdatedAt).ToPagedAsync(page, 20)
        };
        return View(vm);
    }

    public async Task<IActionResult> Create(Guid? soundId, int level = 1)
    {
        ViewBag.Sounds = await SoundOptions();
        return View("Edit", new ContentForm { SoundId = soundId ?? Guid.Empty, Level = level });
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        var c = await Db.ContentItems.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (c is null) return NotFound();
        ViewBag.Sounds = await SoundOptions();
        ViewBag.Item = c;
        ViewBag.Reviews = await Db.ContentReviews.AsNoTracking().Where(r => r.ContentItemId == id).OrderByDescending(r => r.CreatedAt).ToListAsync();
        return View(new ContentForm
        {
            Id = c.Id, SoundId = c.SoundId, Level = c.Level, TextUr = c.TextUr, Transliteration = c.Transliteration,
            PositionInWord = c.PositionInWord, AudioUrl = c.AudioUrl, ExpectedText = c.ExpectedText, ValidatedByTherapist = c.ValidatedByTherapist
        });
    }

    [HttpPost]
    public async Task<IActionResult> Save(ContentForm form, bool submitForReview = false)
    {
        if (form.SoundId == Guid.Empty) ModelState.AddModelError(nameof(form.SoundId), "Choose a sound.");
        if (!ModelState.IsValid)
        {
            ViewBag.Sounds = await SoundOptions();
            return View("Edit", form);
        }

        ContentItem item;
        string action;
        if (form.Id is Guid id)
        {
            item = await Db.ContentItems.FindAsync(id) ?? throw new InvalidOperationException("Content not found");
            // Changing published content creates a new version that must be reviewed again.
            if (item.Status == "Published")
            {
                item.Version++;
                item.Status = "Draft";
            }
            action = "Edited content";
        }
        else
        {
            item = new ContentItem { Status = "Draft", Version = 1 };
            Db.ContentItems.Add(item);
            action = "Created content";
        }

        item.SoundId = form.SoundId;
        item.Level = form.Level;
        item.TextUr = form.TextUr.Trim();
        item.Transliteration = form.Transliteration?.Trim();
        item.PositionInWord = form.Level == 1 ? form.PositionInWord : null;
        item.AudioUrl = form.AudioUrl?.Trim();
        item.ExpectedText = string.IsNullOrWhiteSpace(form.ExpectedText) ? item.TextUr : form.ExpectedText.Trim();
        item.ValidatedByTherapist = form.ValidatedByTherapist;
        item.UpdatedAt = DateTime.UtcNow;
        if (submitForReview) item.Status = "InReview";

        await Db.SaveChangesAsync();
        await Audit.LogAsync(action, "ContentItem", item.Id.ToString(), $"{Ui.LevelName(item.Level)}: {item.TextUr} (v{item.Version}, {item.Status})");
        Flash(submitForReview ? "Saved and sent for review." : "Content saved as draft.");
        return RedirectToAction(nameof(Index), new { soundId = item.SoundId });
    }

    [HttpPost]
    public async Task<IActionResult> SetStatus(Guid id, string status)
    {
        if (status is not ("InReview" or "Archived" or "Draft")) return BadRequest();
        var item = await Db.ContentItems.FindAsync(id);
        if (item is null) return NotFound();
        item.Status = status;
        item.UpdatedAt = DateTime.UtcNow;
        await Db.SaveChangesAsync();
        var label = status switch { "InReview" => "Sent content for review", "Archived" => "Archived content", _ => "Restored content to draft" };
        await Audit.LogAsync(label, "ContentItem", id.ToString(), item.TextUr);
        Flash(label + ".");
        return BackOr(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(Guid id)
    {
        var item = await Db.ContentItems.FindAsync(id);
        if (item is null) return NotFound();
        if (item.Status == "Published")
        {
            Flash("Published content cannot be deleted. Archive it instead.", "danger");
            return BackOr(nameof(Index));
        }
        Db.ContentItems.Remove(item);
        await Db.SaveChangesAsync();
        await Audit.LogAsync("Deleted content", "ContentItem", id.ToString(), item.TextUr);
        Flash("Content deleted.", "secondary");
        return BackOr(nameof(Index));
    }

    private async Task<List<SelectListItem>> SoundOptions() =>
        await Db.Sounds.AsNoTracking().OrderBy(s => s.SortOrder)
            .Select(s => new SelectListItem($"{s.Letter} — {s.NameEn}", s.Id.ToString()))
            .ToListAsync();
}

public class ContentListViewModel
{
    public Guid? SoundId { get; set; }
    public int? Level { get; set; }
    public string? Status { get; set; }
    public string? Q { get; set; }
    public List<SelectListItem> Sounds { get; set; } = new();
    public PagedResult<ContentItem> Result { get; set; } = new();
}

public class ContentForm
{
    public Guid? Id { get; set; }
    [Display(Name = "Sound")] public Guid SoundId { get; set; }
    [Range(1, 5)] public int Level { get; set; } = 1;
    [Required, Display(Name = "Urdu text")] public string TextUr { get; set; } = "";
    public string? Transliteration { get; set; }
    [Display(Name = "Sound position")] public string? PositionInWord { get; set; }
    [Url, Display(Name = "Audio URL")] public string? AudioUrl { get; set; }
    [Display(Name = "Expected text (for scoring)")] public string? ExpectedText { get; set; }
    [Display(Name = "Validated by a therapist")] public bool ValidatedByTherapist { get; set; }
}
