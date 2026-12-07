namespace SpeakEasyAdmin.Models;

public class Therapist
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? City { get; set; }
    public string? Qualification { get; set; }
    public string? Specialization { get; set; }
    public string? LicenseNumber { get; set; }
    public string? Languages { get; set; }
    public decimal? FeeAmount { get; set; }
    public string Status { get; set; } = "Pending";
    public string? RejectionReason { get; set; }
    public string? InfoRequest { get; set; }
    public string DoctorCode { get; set; } = string.Empty;
    public bool EmailVerified { get; set; }
    public decimal? Rating { get; set; }
    public DateTime AppliedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReviewedAt { get; set; }
    public string? ReviewedBy { get; set; }
}

public class Parent
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? City { get; set; }
    public string AuthProvider { get; set; } = "Email";
    public bool IsVerified { get; set; }
    public string Status { get; set; } = "Active";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Child
{
    public Guid Id { get; set; }
    public Guid ParentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Gender { get; set; }
    public int? AgeYears { get; set; }
    public int StreakDays { get; set; }
    public string Status { get; set; } = "Active";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public Parent? Parent { get; set; }
}

public class TherapistLink
{
    public Guid Id { get; set; }
    public Guid TherapistId { get; set; }
    public Guid ChildId { get; set; }
    public string Status { get; set; } = "Requested";
    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
    public string? Note { get; set; }
    public Therapist? Therapist { get; set; }
    public Child? Child { get; set; }
}

public class Appointment
{
    public Guid Id { get; set; }
    public Guid TherapistId { get; set; }
    public Guid ChildId { get; set; }
    public DateTime ScheduledAt { get; set; }
    public string Status { get; set; } = "Scheduled";
    public string Mode { get; set; } = "Online";
    public decimal? FeeAmount { get; set; }
    public Therapist? Therapist { get; set; }
    public Child? Child { get; set; }
}

public class TherapistRating
{
    public Guid Id { get; set; }
    public Guid TherapistId { get; set; }
    public Guid ParentId { get; set; }
    public int Rating { get; set; }
    public string? Review { get; set; }
    public bool IsHidden { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public Therapist? Therapist { get; set; }
    public Parent? Parent { get; set; }
}

public class DeletionRequest
{
    public Guid Id { get; set; }
    public Guid ParentId { get; set; }
    public string? Reason { get; set; }
    public string Status { get; set; } = "Pending";
    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
    public string? ProcessedBy { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public Parent? Parent { get; set; }
}
