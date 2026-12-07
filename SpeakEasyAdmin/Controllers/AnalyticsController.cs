using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SpeakEasyAdmin.Data;
using SpeakEasyAdmin.Infrastructure;
using SpeakEasyAdmin.Services;

namespace SpeakEasyAdmin.Controllers;

public class AnalyticsController : AdminControllerBase
{
    // Dates are grouped in Pakistan time so "today" matches what admins see.
    private static readonly TimeSpan Pkt = TimeSpan.FromHours(5);

    public AnalyticsController(AppDbContext db, AuditService audit) : base(db, audit) { }

    public IActionResult Index() => RedirectToAction(nameof(Practice));

    public async Task<IActionResult> Practice(int days = 30)
    {
        days = days is 7 or 30 or 90 ? days : 30;
        // "from" is a PKT calendar date; fromUtc is the instant that day starts.
        var from = (DateTime.UtcNow + Pkt).Date.AddDays(-days + 1);
        var fromUtc = DateTime.SpecifyKind(from - Pkt, DateTimeKind.Utc);

        var attempts = await Db.PracticeAttempts.AsNoTracking()
            .Where(a => a.CreatedAt >= fromUtc)
            .Select(a => new { a.CreatedAt, a.ChildId, a.Level, a.Accuracy, a.Passed, Letter = a.Sound!.Letter, Name = a.Sound.NameEn })
            .ToListAsync();

        var dayLabels = Enumerable.Range(0, days).Select(i => from.AddDays(i)).ToList();
        var byDay = attempts.GroupBy(a => (a.CreatedAt + Pkt).Date).ToDictionary(g => g.Key, g => g.ToList());

        var vm = new PracticeAnalyticsViewModel
        {
            Days = days,
            TotalAttempts = attempts.Count,
            ActiveChildren = attempts.Select(a => a.ChildId).Distinct().Count(),
            AvgAccuracy = attempts.Count == 0 ? 0 : Math.Round(attempts.Average(a => a.Accuracy), 1),
            PassRate = attempts.Count == 0 ? 0 : Math.Round(100m * attempts.Count(a => a.Passed) / attempts.Count, 1),
            DayLabels = dayLabels.Select(d => d.ToString("dd MMM")).ToList(),
            AttemptsPerDay = dayLabels.Select(d => byDay.TryGetValue(d, out var l) ? l.Count : 0).ToList(),
            ActivePerDay = dayLabels.Select(d => byDay.TryGetValue(d, out var l) ? l.Select(x => x.ChildId).Distinct().Count() : 0).ToList(),
            BySound = attempts.GroupBy(a => new { a.Letter, a.Name })
                .Select(g => new SoundStat(g.Key.Letter, g.Key.Name, g.Count(), Math.Round(g.Average(x => x.Accuracy), 1),
                    Math.Round(100m * g.Count(x => x.Passed) / g.Count(), 1)))
                .OrderBy(s => s.AvgAccuracy).ToList(),
            ByLevel = Enumerable.Range(1, 5).Select(l =>
            {
                var g = attempts.Where(a => a.Level == l).ToList();
                return new LevelStat(Ui.LevelName(l), g.Count, g.Count == 0 ? 0 : Math.Round(g.Average(x => x.Accuracy), 1),
                    g.Count == 0 ? 0 : Math.Round(100m * g.Count(x => x.Passed) / g.Count, 1));
            }).ToList()
        };
        return View(vm);
    }

    public async Task<IActionResult> Therapists()
    {
        var now = DateTime.UtcNow;
        var therapistStatus = await Db.Therapists.GroupBy(t => t.Status).Select(g => new { g.Key, C = g.Count() }).ToListAsync();
        var appts = await Db.Appointments.AsNoTracking()
            .Select(a => new { a.TherapistId, a.ScheduledAt, a.Status, a.Mode, a.FeeAmount })
            .ToListAsync();

        var weekStart = StartOfWeek((now + Pkt).Date).AddDays(-7 * 11);
        var weeks = Enumerable.Range(0, 12).Select(i => weekStart.AddDays(7 * i)).ToList();

        var top = (await Db.Therapists.AsNoTracking().Where(t => t.Status == "Approved")
            .Select(t => new
            {
                t.Id, t.FullName, t.City, t.Rating,
                Completed = Db.Appointments.Count(a => a.TherapistId == t.Id && a.Status == "Completed"),
                Children = Db.TherapistLinks.Count(l => l.TherapistId == t.Id && l.Status == "Accepted"),
                Reviews = Db.TherapistRatings.Count(r => r.TherapistId == t.Id && !r.IsHidden)
            })
            .OrderByDescending(t => t.Completed).ThenByDescending(t => t.Rating)
            .Take(10).ToListAsync())
            .Select(t => new TopTherapist(t.Id, t.FullName, t.City, t.Rating, t.Completed, t.Children, t.Reviews))
            .ToList();

        var vm = new TherapistAnalyticsViewModel
        {
            StatusLabels = therapistStatus.Select(s => s.Key).ToList(),
            StatusCounts = therapistStatus.Select(s => s.C).ToList(),
            AppointmentStatusLabels = appts.GroupBy(a => a.Status).Select(g => g.Key).ToList(),
            AppointmentStatusCounts = appts.GroupBy(a => a.Status).Select(g => g.Count()).ToList(),
            WeekLabels = weeks.Select(w => w.ToString("dd MMM")).ToList(),
            OnlinePerWeek = weeks.Select(w => appts.Count(a => a.Mode == "Online" && InWeek(a.ScheduledAt + Pkt, w))).ToList(),
            InPersonPerWeek = weeks.Select(w => appts.Count(a => a.Mode != "Online" && InWeek(a.ScheduledAt + Pkt, w))).ToList(),
            Upcoming = appts.Count(a => a.ScheduledAt >= now && a.Status == "Scheduled"),
            CompletedTotal = appts.Count(a => a.Status == "Completed"),
            CancelRate = appts.Count == 0 ? 0 : Math.Round(100m * appts.Count(a => a.Status is "Cancelled" or "NoShow") / appts.Count, 1),
            Revenue = appts.Where(a => a.Status == "Completed").Sum(a => a.FeeAmount ?? 0),
            AvgRating = await Db.TherapistRatings.Where(r => !r.IsHidden).AverageAsync(r => (decimal?)r.Rating) ?? 0,
            Top = top
        };
        return View(vm);
    }

    public async Task<IActionResult> Growth()
    {
        var now = DateTime.UtcNow + Pkt;
        var months = Enumerable.Range(0, 12).Select(i => new DateTime(now.Year, now.Month, 1).AddMonths(-11 + i)).ToList();

        var parentDates = await Db.Parents.Select(p => p.CreatedAt).ToListAsync();
        var childDates = await Db.Children.Select(c => c.CreatedAt).ToListAsync();
        var therapistDates = await Db.Therapists.Select(t => t.AppliedAt).ToListAsync();

        List<int> PerMonth(List<DateTime> dates) => months
            .Select(m => dates.Count(d => { var p = d + Pkt; return p.Year == m.Year && p.Month == m.Month; })).ToList();
        List<int> Cumulative(List<DateTime> dates) => months
            .Select(m => dates.Count(d => d + Pkt < m.AddMonths(1))).ToList();

        var cities = await Db.Parents.GroupBy(p => p.City ?? "Unknown").Select(g => new { g.Key, C = g.Count() })
            .OrderByDescending(x => x.C).Take(8).ToListAsync();
        var providers = await Db.Parents.GroupBy(p => p.AuthProvider).Select(g => new { g.Key, C = g.Count() }).ToListAsync();
        var ages = await Db.Children.Where(c => c.AgeYears != null).GroupBy(c => c.AgeYears!.Value).Select(g => new { g.Key, C = g.Count() })
            .OrderBy(x => x.Key).ToListAsync();

        var weekAgo = DateTime.UtcNow.AddDays(-7);
        var monthAgo = DateTime.UtcNow.AddDays(-30);
        var vm = new GrowthViewModel
        {
            MonthLabels = months.Select(m => m.ToString("MMM yy")).ToList(),
            ParentsPerMonth = PerMonth(parentDates),
            ChildrenPerMonth = PerMonth(childDates),
            TherapistsPerMonth = PerMonth(therapistDates),
            ParentsCumulative = Cumulative(parentDates),
            ChildrenCumulative = Cumulative(childDates),
            CityLabels = cities.Select(c => c.Key).ToList(),
            CityCounts = cities.Select(c => c.C).ToList(),
            ProviderLabels = providers.Select(p => p.Key).ToList(),
            ProviderCounts = providers.Select(p => p.C).ToList(),
            AgeLabels = ages.Select(a => $"{a.Key} yrs").ToList(),
            AgeCounts = ages.Select(a => a.C).ToList(),
            TotalParents = parentDates.Count,
            TotalChildren = childDates.Count,
            NewParents30 = parentDates.Count(d => d >= monthAgo),
            Wau = await Db.PracticeAttempts.Where(a => a.CreatedAt >= weekAgo).Select(a => a.ChildId).Distinct().CountAsync(),
            Mau = await Db.PracticeAttempts.Where(a => a.CreatedAt >= monthAgo).Select(a => a.ChildId).Distinct().CountAsync()
        };
        return View(vm);
    }

    private static DateTime StartOfWeek(DateTime d) => d.AddDays(-(((int)d.DayOfWeek + 6) % 7));
    private static bool InWeek(DateTime d, DateTime weekStart) => d >= weekStart && d < weekStart.AddDays(7);
}

public record SoundStat(string Letter, string Name, int Attempts, decimal AvgAccuracy, decimal PassRate);
public record LevelStat(string Level, int Attempts, decimal AvgAccuracy, decimal PassRate);
public record TopTherapist(Guid Id, string Name, string? City, decimal? Rating, int Completed, int Children, int Reviews);

public class PracticeAnalyticsViewModel
{
    public int Days { get; set; }
    public int TotalAttempts { get; set; }
    public int ActiveChildren { get; set; }
    public decimal AvgAccuracy { get; set; }
    public decimal PassRate { get; set; }
    public List<string> DayLabels { get; set; } = new();
    public List<int> AttemptsPerDay { get; set; } = new();
    public List<int> ActivePerDay { get; set; } = new();
    public List<SoundStat> BySound { get; set; } = new();
    public List<LevelStat> ByLevel { get; set; } = new();
}

public class TherapistAnalyticsViewModel
{
    public List<string> StatusLabels { get; set; } = new();
    public List<int> StatusCounts { get; set; } = new();
    public List<string> AppointmentStatusLabels { get; set; } = new();
    public List<int> AppointmentStatusCounts { get; set; } = new();
    public List<string> WeekLabels { get; set; } = new();
    public List<int> OnlinePerWeek { get; set; } = new();
    public List<int> InPersonPerWeek { get; set; } = new();
    public int Upcoming { get; set; }
    public int CompletedTotal { get; set; }
    public decimal CancelRate { get; set; }
    public decimal Revenue { get; set; }
    public decimal AvgRating { get; set; }
    public List<TopTherapist> Top { get; set; } = new();
}

public class GrowthViewModel
{
    public List<string> MonthLabels { get; set; } = new();
    public List<int> ParentsPerMonth { get; set; } = new();
    public List<int> ChildrenPerMonth { get; set; } = new();
    public List<int> TherapistsPerMonth { get; set; } = new();
    public List<int> ParentsCumulative { get; set; } = new();
    public List<int> ChildrenCumulative { get; set; } = new();
    public List<string> CityLabels { get; set; } = new();
    public List<int> CityCounts { get; set; } = new();
    public List<string> ProviderLabels { get; set; } = new();
    public List<int> ProviderCounts { get; set; } = new();
    public List<string> AgeLabels { get; set; } = new();
    public List<int> AgeCounts { get; set; } = new();
    public int TotalParents { get; set; }
    public int TotalChildren { get; set; }
    public int NewParents30 { get; set; }
    public int Wau { get; set; }
    public int Mau { get; set; }
}
