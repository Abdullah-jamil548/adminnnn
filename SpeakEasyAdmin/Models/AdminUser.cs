namespace SpeakEasyAdmin.Models;

public class AdminUser
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = "SuperAdmin";
    public bool IsActive { get; set; } = true;
    public int FailedLoginCount { get; set; }
    public DateTime? LockedUntil { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public static class AdminRoles
{
    public const string SuperAdmin = "SuperAdmin";
    public const string ContentReviewer = "ContentReviewer";
    public const string SupportAgent = "SupportAgent";
}
