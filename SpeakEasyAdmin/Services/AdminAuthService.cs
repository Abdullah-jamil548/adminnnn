using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using SpeakEasyAdmin.Data;
using SpeakEasyAdmin.Models;

namespace SpeakEasyAdmin.Services;

public static class ClaimsPrincipalExtensions
{
    public static string Email(this ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.Email) ?? string.Empty;

    public static string DisplayName(this ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.GivenName) ?? user.Email();
}

public class AdminAuthService
{
    private readonly AppDbContext _db;
    private readonly IPasswordHasher<AdminUser> _hasher;
    public const int MaxFailedAttempts = 5;
    public const int LockoutMinutes = 15;

    public AdminAuthService(AppDbContext db, IPasswordHasher<AdminUser> hasher)
    {
        _db = db;
        _hasher = hasher;
    }

    public async Task<AdminUser?> ValidateLoginAsync(string email, string password)
    {
        var admin = _db.Admins.FirstOrDefault(a => a.Email == email && a.IsActive);
        if (admin is null) return null;

        if (admin.LockedUntil.HasValue && admin.LockedUntil.Value > DateTime.UtcNow)
            return null;

        var result = _hasher.VerifyHashedPassword(admin, admin.PasswordHash, password);
        if (result == PasswordVerificationResult.Failed)
        {
            admin.FailedLoginCount++;
            if (admin.FailedLoginCount >= MaxFailedAttempts)
                admin.LockedUntil = DateTime.UtcNow.AddMinutes(LockoutMinutes);
            await _db.SaveChangesAsync();
            return null;
        }

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
            admin.PasswordHash = _hasher.HashPassword(admin, password);

        admin.FailedLoginCount = 0;
        admin.LockedUntil = null;
        await _db.SaveChangesAsync();
        return admin;
    }

    public static ClaimsPrincipal BuildPrincipal(AdminUser admin)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.Email, admin.Email),
            new(ClaimTypes.GivenName, admin.FullName),
            new(ClaimTypes.Role, admin.Role)
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return new ClaimsPrincipal(identity);
    }

    public static async Task SignInAsync(HttpContext http, AdminUser admin)
    {
        var principal = BuildPrincipal(admin);
        await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal,
            new AuthenticationProperties { IsPersistent = true, ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8) });
    }

    public static async Task SignOutAsync(HttpContext http) =>
        await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

    /// <summary>
    /// Ensures the seeded admin can log in: if the stored hash is not a valid ASP.NET
    /// Core Identity hash (e.g. the migration placeholder), replace it with the hash of
    /// the configured default password.
    /// </summary>
    public async Task EnsureSeedAdminUsableAsync(string defaultPassword)
    {
        var admin = _db.Admins.FirstOrDefault(a => a.Email == "admin@speakeasy.pk");
        if (admin is null || string.IsNullOrWhiteSpace(defaultPassword)) return;

        bool needsReset;
        try
        {
            needsReset = _hasher.VerifyHashedPassword(admin, admin.PasswordHash, "probe") ==
                         PasswordVerificationResult.Failed &&
                         admin.PasswordHash.Contains("demoHASH");
        }
        catch
        {
            needsReset = true;
        }

        if (needsReset || !LooksLikeAspNetHash(admin.PasswordHash))
        {
            admin.PasswordHash = _hasher.HashPassword(admin, defaultPassword);
            await _db.SaveChangesAsync();
        }
    }

    private static bool LooksLikeAspNetHash(string hash) =>
        hash.StartsWith("AQAAAA", StringComparison.Ordinal) || hash.Contains("PHC=");
}
