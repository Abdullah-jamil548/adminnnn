using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SpeakEasyAdmin.Data;

namespace SpeakEasyAdmin.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly AppDbContext _db;

    public DashboardController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var now = DateTime.UtcNow;
        var weekAgo = now.AddDays(-7);

        var vm = new DashboardViewModel
        {
            ParentCount = await _db.Parents.CountAsync(),
            ChildCount = await _db.Children.CountAsync(),
            ApprovedTherapistCount = await _db.Therapists.CountAsync(t => t.Status == "Approved"),
            PendingApplicationCount = await _db.Therapists.CountAsync(t => t.Status == "Pending"),
            AttemptsToday = await _db.PracticeAttempts.CountAsync(a => a.CreatedAt >= now.Date),
            SessionsThisWeek = await _db.Appointments.CountAsync(a => a.ScheduledAt >= weekAgo && a.ScheduledAt <= now.AddDays(7)),

            PendingApprovals = await _db.Therapists
                .Where(t => t.Status == "Pending")
                .OrderBy(t => t.AppliedAt)
                .Take(5)
                .Select(t => new PendingApprovalRow(t.Id, t.FullName, t.Specialization ?? "", t.AppliedAt, t.EmailVerified))
                .ToListAsync(),

            RecentActivity = await _db.AuditLogs
                .OrderByDescending(l => l.CreatedAt)
                .Take(6)
                .Select(l => new ActivityRow(l.Action, l.Entity, l.Details ?? "", l.CreatedAt))
                .ToListAsync(),

            OpenSupport = await _db.SupportMessages.CountAsync(s => s.Status == "Open"),
            PendingDeletions = await _db.DeletionRequests.CountAsync(d => d.Status == "Pending"),
            InReviewContent = await _db.ContentItems.CountAsync(c => c.Status == "InReview")
        };

        // 30-day active children
        var cutoff = now.Date.AddDays(-30);
        var attempts = await _db.PracticeAttempts
            .Where(a => a.CreatedAt >= cutoff)
            .Select(a => new { a.CreatedAt, a.ChildId })
            .ToListAsync();
        vm.ActiveChildren = attempts
            .GroupBy(a => a.CreatedAt.AddHours(5).Date)
            .OrderBy(g => g.Key)
            .Select(g => new DailyPoint(g.Key.ToString("MMM d"), g.Select(x => x.ChildId).Distinct().Count()))
            .ToList();

        // Accuracy by sound
        var bySound = await _db.PracticeAttempts
            .GroupBy(a => a.Sound.Letter)
            .Select(g => new { Letter = g.Key, Avg = g.Average(x => x.Accuracy) })
            .ToListAsync();
        vm.AccuracyBySound = bySound
            .Select(x => new DailyPoint(x.Letter, Math.Round(x.Avg, 1)))
            .ToList();

        // Alerts
        var alerts = new List<AlertRow>();
        if (vm.PendingApplicationCount > 0)
            alerts.Add(new AlertRow("warning", $"{vm.PendingApplicationCount} therapist application(s) awaiting review", "Therapists", "Applications"));
        if (vm.InReviewContent > 0)
            alerts.Add(new AlertRow("info", $"{vm.InReviewContent} content item(s) in review", "ContentReview", "Index"));
        if (vm.OpenSupport > 0)
            alerts.Add(new AlertRow("info", $"{vm.OpenSupport} open support message(s)", "Support", "Index"));
        if (vm.PendingDeletions > 0)
            alerts.Add(new AlertRow("danger", $"{vm.PendingDeletions} account deletion request(s) to process", "DeletionRequests", "Index"));
        vm.Alerts = alerts;

        ViewData["PendingCount"] = vm.PendingApplicationCount;
        return View(vm);
    }
}

public class DashboardViewModel
{
    public int ParentCount { get; set; }
    public int ChildCount { get; set; }
    public int ApprovedTherapistCount { get; set; }
    public int PendingApplicationCount { get; set; }
    public int AttemptsToday { get; set; }
    public int SessionsThisWeek { get; set; }
    public int OpenSupport { get; set; }
    public int PendingDeletions { get; set; }
    public int InReviewContent { get; set; }
    public List<DailyPoint> ActiveChildren { get; set; } = new();
    public List<DailyPoint> AccuracyBySound { get; set; } = new();
    public List<PendingApprovalRow> PendingApprovals { get; set; } = new();
    public List<ActivityRow> RecentActivity { get; set; } = new();
    public List<AlertRow> Alerts { get; set; } = new();
}

public record DailyPoint(string Label, decimal Value);
public record PendingApprovalRow(Guid Id, string Name, string Specialization, DateTime AppliedAt, bool EmailVerified);
public record ActivityRow(string Action, string Entity, string Details, DateTime At);
public record AlertRow(string Kind, string Message, string Controller, string Action);
