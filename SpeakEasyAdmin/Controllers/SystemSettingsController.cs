using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SpeakEasyAdmin.Data;
using SpeakEasyAdmin.Infrastructure;
using SpeakEasyAdmin.Services;

namespace SpeakEasyAdmin.Controllers;

[Authorize(Policy = "SuperAdminOnly")]
public class SystemSettingsController : AdminControllerBase
{
    private readonly SettingsService _settings;

    public SystemSettingsController(AppDbContext db, AuditService audit, SettingsService settings) : base(db, audit)
        => _settings = settings;

    public static readonly SettingField[] Fields =
    {
        new("General", "app.name", "App name", "text", "SpeakEasy"),
        new("General", "app.support_email", "Support email", "email", "support@speakeasy.pk"),
        new("General", "app.support_phone", "Support phone", "text", ""),
        new("General", "app.maintenance_mode", "Maintenance mode (apps show a notice)", "switch", "false"),
        new("General", "app.allow_parent_signup", "Allow new parent sign-ups", "switch", "true"),
        new("General", "app.allow_therapist_signup", "Allow new therapist applications", "switch", "true"),
        new("Pages", "page.about", "About page", "textarea", ""),
        new("Pages", "page.privacy_policy", "Privacy policy", "textarea", ""),
        new("Pages", "page.terms", "Terms of use", "textarea", ""),
        new("Email templates", "email.therapist_approved", "Therapist approved", "textarea",
            "Dear {name},\n\nYour SpeakEasy therapist application has been approved. Your doctor code is {doctor_code}.\n\nSpeakEasy Team"),
        new("Email templates", "email.therapist_rejected", "Therapist rejected", "textarea",
            "Dear {name},\n\nWe could not approve your application.\nReason: {reason}\n\nSpeakEasy Team"),
        new("Email templates", "email.password_reset", "Admin password reset", "textarea",
            "Use this link to reset your SpeakEasy Admin password: {link}"),
    };

    public async Task<IActionResult> Index()
    {
        var values = await _settings.GetAsync(Fields.Select(f => f.Key));
        foreach (var f in Fields)
            values.TryAdd(f.Key, f.Default);
        return View(values);
    }

    [HttpPost]
    public async Task<IActionResult> Index(IFormCollection form)
    {
        var values = new Dictionary<string, string>();
        foreach (var f in Fields)
        {
            var name = f.Key.Replace('.', '_');
            values[f.Key] = f.Type == "switch"
                ? (form[name].Contains("true") ? "true" : "false")
                : form[name].ToString().Trim();
        }
        var changed = await _settings.SaveAsync(values);
        if (changed.Count > 0)
            await Audit.LogAsync("Updated system settings", "Settings", "system", string.Join(", ", changed));
        Flash(changed.Count > 0 ? $"Saved {changed.Count} setting(s)." : "No changes to save.", changed.Count > 0 ? "success" : "secondary");
        return RedirectToAction(nameof(Index));
    }
}

public record SettingField(string Group, string Key, string Label, string Type, string Default);
