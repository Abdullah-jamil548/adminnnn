using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SpeakEasyAdmin.Data;
using SpeakEasyAdmin.Infrastructure;
using SpeakEasyAdmin.Models;
using SpeakEasyAdmin.Services;

namespace SpeakEasyAdmin.Controllers;

[Authorize(Policy = "ContentRoles")]
public class SoundsController : AdminControllerBase
{
    public SoundsController(AppDbContext db, AuditService audit) : base(db, audit) { }

    public async Task<IActionResult> Index()
    {
        var rows = await Db.Sounds.AsNoTracking().OrderBy(s => s.SortOrder).ThenBy(s => s.NameEn)
            .Select(s => new SoundRow(s,
                Db.ContentItems.Count(c => c.SoundId == s.Id),
                Db.ContentItems.Count(c => c.SoundId == s.Id && c.Status == "Published"),
                Db.PracticeAttempts.Count(a => a.SoundId == s.Id)))
            .ToListAsync();
        return View(rows);
    }

    public IActionResult Create() => View("Edit", new SoundForm { SortOrder = 0 });

    public async Task<IActionResult> Edit(Guid id)
    {
        var s = await Db.Sounds.FindAsync(id);
        if (s is null) return NotFound();
        return View(new SoundForm { Id = s.Id, Letter = s.Letter, NameEn = s.NameEn, NameUr = s.NameUr, Ipa = s.Ipa, Description = s.Description, SortOrder = s.SortOrder });
    }

    [HttpPost]
    public async Task<IActionResult> Save(SoundForm form)
    {
        if (!ModelState.IsValid) return View("Edit", form);

        Sound entity;
        if (form.Id is Guid id)
        {
            entity = await Db.Sounds.FindAsync(id) ?? throw new InvalidOperationException("Sound not found");
        }
        else
        {
            entity = new Sound();
            Db.Sounds.Add(entity);
        }
        entity.Letter = form.Letter.Trim();
        entity.NameEn = form.NameEn.Trim();
        entity.NameUr = form.NameUr.Trim();
        entity.Ipa = form.Ipa?.Trim();
        entity.Description = form.Description?.Trim();
        entity.SortOrder = form.SortOrder;
        await Db.SaveChangesAsync();
        await Audit.LogAsync(form.Id is null ? "Added sound" : "Edited sound", "Sound", entity.Id.ToString(), $"{entity.Letter} ({entity.NameEn})");
        Flash($"Sound {entity.NameEn} saved.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(Guid id)
    {
        var s = await Db.Sounds.FindAsync(id);
        if (s is null) return NotFound();
        var inUse = await Db.ContentItems.AnyAsync(c => c.SoundId == id) || await Db.PracticeAttempts.AnyAsync(a => a.SoundId == id);
        if (inUse)
        {
            Flash($"{s.NameEn} has content or practice history and cannot be deleted. Archive its content instead.", "danger");
            return RedirectToAction(nameof(Index));
        }
        Db.Sounds.Remove(s);
        await Db.SaveChangesAsync();
        await Audit.LogAsync("Deleted sound", "Sound", id.ToString(), s.NameEn);
        Flash($"{s.NameEn} deleted.", "secondary");
        return RedirectToAction(nameof(Index));
    }
}

public record SoundRow(Sound Sound, int ContentCount, int PublishedCount, int AttemptCount);

public class SoundForm
{
    public Guid? Id { get; set; }
    [Required, StringLength(10)] public string Letter { get; set; } = "";
    [Required, Display(Name = "English name")] public string NameEn { get; set; } = "";
    [Required, Display(Name = "Urdu name")] public string NameUr { get; set; } = "";
    [Display(Name = "IPA")] public string? Ipa { get; set; }
    public string? Description { get; set; }
    [Display(Name = "Sort order")] public int SortOrder { get; set; }
}
