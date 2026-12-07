using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SpeakEasyAdmin.Data;
using SpeakEasyAdmin.Infrastructure;
using SpeakEasyAdmin.Services;

namespace SpeakEasyAdmin.Controllers;

[Authorize(Policy = "SuperAdminOnly")]
public class ScoringSettingsController : AdminControllerBase
{
    private readonly SettingsService _settings;

    public ScoringSettingsController(AppDbContext db, AuditService audit, SettingsService settings) : base(db, audit)
        => _settings = settings;

    public async Task<IActionResult> Index()
    {
        var s = await _settings.GetAsync(ScoringForm.Keys);
        return View(ScoringForm.From(s));
    }

    [HttpPost]
    public async Task<IActionResult> Index(ScoringForm form)
    {
        if (form.WarnThreshold >= form.PassThreshold)
            ModelState.AddModelError(nameof(form.WarnThreshold), "The 'almost there' score must be lower than the pass score.");
        if (!ModelState.IsValid) return View(form);

        var changed = await _settings.SaveAsync(form.ToDictionary());
        if (changed.Count > 0)
            await Audit.LogAsync("Updated scoring settings", "Settings", "scoring", string.Join(", ", changed.Select(k => $"{k}={form.ToDictionary()[k]}")));
        Flash(changed.Count > 0 ? "Scoring settings saved." : "No changes to save.", changed.Count > 0 ? "success" : "secondary");
        return RedirectToAction(nameof(Index));
    }
}

public class ScoringForm
{
    public static readonly string[] Keys =
    {
        "scoring.pass_threshold", "scoring.warn_threshold", "scoring.passes_to_unlock",
        "scoring.max_attempts_per_item", "scoring.daily_goal_minutes", "scoring.strict_mode"
    };

    [Range(1, 100), Display(Name = "Pass score (%)")] public int PassThreshold { get; set; } = 70;
    [Range(0, 99), Display(Name = "\"Almost there\" score (%)")] public int WarnThreshold { get; set; } = 50;
    [Range(1, 20), Display(Name = "Passes needed to unlock next level")] public int PassesToUnlock { get; set; } = 3;
    [Range(1, 50), Display(Name = "Max attempts per item per session")] public int MaxAttemptsPerItem { get; set; } = 5;
    [Range(1, 120), Display(Name = "Daily practice goal (minutes)")] public int DailyGoalMinutes { get; set; } = 10;
    [Display(Name = "Strict pronunciation mode")] public bool StrictMode { get; set; }

    public static ScoringForm From(Dictionary<string, string> s)
    {
        int I(string k, int d) => s.TryGetValue(k, out var v) && int.TryParse(v, out var n) ? n : d;
        return new ScoringForm
        {
            PassThreshold = I(Keys[0], 70),
            WarnThreshold = I(Keys[1], 50),
            PassesToUnlock = I(Keys[2], 3),
            MaxAttemptsPerItem = I(Keys[3], 5),
            DailyGoalMinutes = I(Keys[4], 10),
            StrictMode = s.TryGetValue(Keys[5], out var b) && b == "true"
        };
    }

    public Dictionary<string, string> ToDictionary() => new()
    {
        [Keys[0]] = PassThreshold.ToString(CultureInfo.InvariantCulture),
        [Keys[1]] = WarnThreshold.ToString(CultureInfo.InvariantCulture),
        [Keys[2]] = PassesToUnlock.ToString(CultureInfo.InvariantCulture),
        [Keys[3]] = MaxAttemptsPerItem.ToString(CultureInfo.InvariantCulture),
        [Keys[4]] = DailyGoalMinutes.ToString(CultureInfo.InvariantCulture),
        [Keys[5]] = StrictMode ? "true" : "false"
    };
}
