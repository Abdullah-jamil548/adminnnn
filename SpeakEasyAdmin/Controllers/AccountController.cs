using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SpeakEasyAdmin.Data;
using SpeakEasyAdmin.Models;
using SpeakEasyAdmin.Services;

namespace SpeakEasyAdmin.Controllers;

public class AccountController : Controller
{
    private readonly AppDbContext _db;
    private readonly AdminAuthService _auth;
    private readonly AuditService _audit;
    private readonly IPasswordHasher<AdminUser> _hasher;
    private readonly ILogger<AccountController> _logger;

    public AccountController(AppDbContext db, AdminAuthService auth, AuditService audit,
        IPasswordHasher<AdminUser> hasher, ILogger<AccountController> logger)
    {
        _db = db;
        _auth = auth;
        _audit = audit;
        _hasher = hasher;
        _logger = logger;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Dashboard");
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        if (!ModelState.IsValid) return View(model);

        var admin = await _auth.ValidateLoginAsync(model.Email.Trim(), model.Password);
        if (admin is null)
        {
            var locked = _db.Admins.FirstOrDefault(a =>
                a.Email == model.Email && a.LockedUntil.HasValue && a.LockedUntil > DateTime.UtcNow);
            ModelState.AddModelError(string.Empty, locked is not null
                ? $"Too many failed attempts. Try again in {AdminAuthService.LockoutMinutes} minutes."
                : "Invalid email or password.");
            await _audit.LogAsync("Failed login attempt", "AdminUser", model.Email);
            return View(model);
        }

        await AdminAuthService.SignInAsync(HttpContext, admin);
        await _audit.LogAsync("Signed in", "AdminUser", admin.Id.ToString());
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);
        return RedirectToAction("Index", "Dashboard");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await AdminAuthService.SignOutAsync(HttpContext);
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult ForgotPassword() => View(new ForgotPasswordViewModel());

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        // In production this sends a reset email; in the demo it reveals the token inline.
        var admin = _db.Admins.FirstOrDefault(a => a.Email == model.Email.Trim());
        string? token = null;
        if (admin is not null)
        {
            token = Convert.ToBase64String(Guid.NewGuid().ToByteArray())
                .Replace("+", "-").Replace("/", "_");
            TempData["ResetToken_" + token] = admin.Email;
        }
        ViewBag.Token = token;
        return View("ForgotPasswordConfirmation");
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult ResetPassword(string? token = null)
    {
        if (string.IsNullOrEmpty(token) || TempData["ResetToken_" + token] is not string email)
            return RedirectToAction(nameof(Login));
        ViewBag.Email = email;
        ViewBag.Token = token;
        return View(new ResetPasswordViewModel { Token = token });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        if (TempData["ResetToken_" + model.Token] is not string email)
            return RedirectToAction(nameof(Login));

        var admin = _db.Admins.FirstOrDefault(a => a.Email == email);
        if (admin is null) return RedirectToAction(nameof(Login));

        admin.PasswordHash = _hasher.HashPassword(admin, model.Password);
        admin.FailedLoginCount = 0;
        admin.LockedUntil = null;
        await _db.SaveChangesAsync();
        await _audit.LogAsync("Password reset", "AdminUser", admin.Id.ToString());
        TempData["Flash"] = "Password updated. You can sign in now.";
        TempData["FlashKind"] = "success";
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    [Authorize]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var email = User.Email();
        var admin = _db.Admins.FirstOrDefault(a => a.Email == email);
        if (admin is null) return RedirectToAction(nameof(Login));

        if (_hasher.VerifyHashedPassword(admin, admin.PasswordHash, model.CurrentPassword) == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(string.Empty, "Current password is incorrect.");
            return View(model);
        }

        admin.PasswordHash = _hasher.HashPassword(admin, model.NewPassword);
        await _db.SaveChangesAsync();
        await _audit.LogAsync("Changed own password", "AdminUser", admin.Id.ToString());
        TempData["Flash"] = "Password changed.";
        return RedirectToAction("Index", "SystemSettings");
    }

    [AllowAnonymous]
    public IActionResult Denied() => View();
}

public class LoginViewModel
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;
}

public class ForgotPasswordViewModel
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;
}

public class ResetPasswordViewModel
{
    public string Token { get; set; } = string.Empty;

    [Required, MinLength(8)]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Required, Compare(nameof(Password))]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class ChangePasswordViewModel
{
    [Required, DataType(DataType.Password)]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required, MinLength(8)]
    [DataType(DataType.Password)]
    public string NewPassword { get; set; } = string.Empty;

    [Required, Compare(nameof(NewPassword))]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = string.Empty;
}
