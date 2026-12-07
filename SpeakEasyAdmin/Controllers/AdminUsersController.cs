using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SpeakEasyAdmin.Data;
using SpeakEasyAdmin.Infrastructure;
using SpeakEasyAdmin.Models;
using SpeakEasyAdmin.Services;

namespace SpeakEasyAdmin.Controllers;

[Authorize(Policy = "SuperAdminOnly")]
public class AdminUsersController : AdminControllerBase
{
    private readonly IPasswordHasher<AdminUser> _hasher;
    public static readonly string[] Roles = { AdminRoles.SuperAdmin, AdminRoles.ContentReviewer, AdminRoles.SupportAgent };

    public AdminUsersController(AppDbContext db, AuditService audit, IPasswordHasher<AdminUser> hasher) : base(db, audit)
        => _hasher = hasher;

    public async Task<IActionResult> Index()
    {
        var admins = await Db.Admins.AsNoTracking().OrderBy(a => a.Role).ThenBy(a => a.FullName).ToListAsync();
        var emails = admins.Select(a => a.Email).ToList();
        ViewBag.LastActive = await Db.AuditLogs.Where(l => emails.Contains(l.AdminEmail))
            .GroupBy(l => l.AdminEmail).Select(g => new { g.Key, Last = g.Max(x => x.CreatedAt) })
            .ToDictionaryAsync(x => x.Key, x => x.Last);
        return View(admins);
    }

    [HttpPost]
    public async Task<IActionResult> Create(NewAdminForm form)
    {
        if (!Roles.Contains(form.Role)) ModelState.AddModelError(nameof(form.Role), "Invalid role.");
        if (await Db.Admins.AnyAsync(a => a.Email == form.Email.Trim().ToLower()))
            ModelState.AddModelError(nameof(form.Email), "An admin with this email already exists.");
        if (!ModelState.IsValid)
        {
            Flash(string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)), "danger");
            return RedirectToAction(nameof(Index));
        }

        var admin = new AdminUser { Email = form.Email.Trim().ToLower(), FullName = form.FullName.Trim(), Role = form.Role, IsActive = true };
        var temp = TempPassword();
        admin.PasswordHash = _hasher.HashPassword(admin, temp);
        Db.Admins.Add(admin);
        await Db.SaveChangesAsync();
        await Audit.LogAsync("Created admin", "Admin", admin.Id.ToString(), $"{admin.Email} as {admin.Role}");
        TempData["TempPassword"] = $"{admin.Email}|{temp}";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> SetRole(Guid id, string role)
    {
        if (!Roles.Contains(role)) return BadRequest();
        var a = await Db.Admins.FindAsync(id);
        if (a is null) return NotFound();
        if (a.Email == CurrentEmail)
        {
            Flash("You cannot change your own role.", "danger");
            return RedirectToAction(nameof(Index));
        }
        if (a.Role == AdminRoles.SuperAdmin && role != AdminRoles.SuperAdmin && !await OtherActiveSuperAdminExists(a.Id))
        {
            Flash("At least one active Super Admin must remain.", "danger");
            return RedirectToAction(nameof(Index));
        }
        var old = a.Role;
        a.Role = role;
        await Db.SaveChangesAsync();
        await Audit.LogAsync("Changed admin role", "Admin", id.ToString(), $"{a.Email}: {old} → {role}");
        Flash($"{a.FullName} is now {role}. The change applies at their next sign-in.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> ToggleActive(Guid id)
    {
        var a = await Db.Admins.FindAsync(id);
        if (a is null) return NotFound();
        if (a.Email == CurrentEmail)
        {
            Flash("You cannot deactivate your own account.", "danger");
            return RedirectToAction(nameof(Index));
        }
        if (a.IsActive && a.Role == AdminRoles.SuperAdmin && !await OtherActiveSuperAdminExists(a.Id))
        {
            Flash("At least one active Super Admin must remain.", "danger");
            return RedirectToAction(nameof(Index));
        }
        a.IsActive = !a.IsActive;
        await Db.SaveChangesAsync();
        await Audit.LogAsync(a.IsActive ? "Activated admin" : "Deactivated admin", "Admin", id.ToString(), a.Email);
        Flash(a.IsActive ? $"{a.FullName} can sign in again." : $"{a.FullName} can no longer sign in.", a.IsActive ? "success" : "secondary");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Unlock(Guid id)
    {
        var a = await Db.Admins.FindAsync(id);
        if (a is null) return NotFound();
        a.FailedLoginCount = 0;
        a.LockedUntil = null;
        await Db.SaveChangesAsync();
        await Audit.LogAsync("Unlocked admin", "Admin", id.ToString(), a.Email);
        Flash($"{a.FullName} unlocked.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> ResetPassword(Guid id)
    {
        var a = await Db.Admins.FindAsync(id);
        if (a is null) return NotFound();
        var temp = TempPassword();
        a.PasswordHash = _hasher.HashPassword(a, temp);
        a.FailedLoginCount = 0;
        a.LockedUntil = null;
        await Db.SaveChangesAsync();
        await Audit.LogAsync("Reset admin password", "Admin", id.ToString(), a.Email);
        TempData["TempPassword"] = $"{a.Email}|{temp}";
        return RedirectToAction(nameof(Index));
    }

    private Task<bool> OtherActiveSuperAdminExists(Guid excludeId) =>
        Db.Admins.AnyAsync(x => x.Id != excludeId && x.IsActive && x.Role == AdminRoles.SuperAdmin);

    private static string TempPassword()
    {
        const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789";
        var body = new string(Enumerable.Range(0, 10).Select(_ => chars[RandomNumberGenerator.GetInt32(chars.Length)]).ToArray());
        return body + "@" + RandomNumberGenerator.GetInt32(10, 99);
    }
}

public class NewAdminForm
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, Display(Name = "Full name")] public string FullName { get; set; } = "";
    [Required] public string Role { get; set; } = AdminRoles.SupportAgent;
}
