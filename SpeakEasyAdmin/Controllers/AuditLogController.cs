using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SpeakEasyAdmin.Data;
using SpeakEasyAdmin.Infrastructure;
using SpeakEasyAdmin.Models;
using SpeakEasyAdmin.Services;

namespace SpeakEasyAdmin.Controllers;

[Authorize(Policy = "SuperAdminOnly")]
public class AuditLogController : AdminControllerBase
{
    public AuditLogController(AppDbContext db, AuditService audit) : base(db, audit) { }

    public async Task<IActionResult> Index(string? admin, string? entity, string? q, DateTime? from, DateTime? to, int page = 1)
    {
        var vm = new AuditLogViewModel
        {
            Admin = admin, Entity = entity, Q = q, From = from, To = to,
            Admins = await Db.AuditLogs.Select(l => l.AdminEmail).Distinct().OrderBy(x => x).ToListAsync(),
            Entities = await Db.AuditLogs.Select(l => l.Entity).Distinct().OrderBy(x => x).ToListAsync(),
            Result = await Filter(admin, entity, q, from, to).OrderByDescending(l => l.CreatedAt).ToPagedAsync(page, 25)
        };
        return View(vm);
    }

    public async Task<IActionResult> Export(string? admin, string? entity, string? q, DateTime? from, DateTime? to)
    {
        var rows = await Filter(admin, entity, q, from, to).OrderByDescending(l => l.CreatedAt).Take(10000).ToListAsync();
        var sb = new StringBuilder();
        using (var csv = new CsvHelper.CsvWriter(new StringWriter(sb), CultureInfo.InvariantCulture))
        {
            csv.WriteField("Time (PKT)"); csv.WriteField("Admin"); csv.WriteField("Action"); csv.WriteField("Entity"); csv.WriteField("Entity ID"); csv.WriteField("Details");
            await csv.NextRecordAsync();
            foreach (var r in rows)
            {
                csv.WriteField(Ui.Pkt(r.CreatedAt, "yyyy-MM-dd HH:mm:ss"));
                csv.WriteField(r.AdminEmail); csv.WriteField(r.Action); csv.WriteField(r.Entity); csv.WriteField(r.EntityId); csv.WriteField(r.Details);
                await csv.NextRecordAsync();
            }
        }
        await Audit.LogAsync("Exported audit log", "AuditLog", null, $"{rows.Count} rows");
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv", $"speakeasy-audit-{DateTime.UtcNow.AddHours(5):yyyyMMdd-HHmm}.csv");
    }

    private IQueryable<AuditLog> Filter(string? admin, string? entity, string? q, DateTime? from, DateTime? to)
    {
        var query = Db.AuditLogs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(admin)) query = query.Where(l => l.AdminEmail == admin);
        if (!string.IsNullOrWhiteSpace(entity)) query = query.Where(l => l.Entity == entity);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = $"%{q.Trim()}%";
            query = query.Where(l => EF.Functions.ILike(l.Action, term) || (l.Details != null && EF.Functions.ILike(l.Details, term)));
        }
        // Dates are picked in PKT; convert the day boundaries to UTC.
        if (from.HasValue) { var f = DateTime.SpecifyKind(from.Value.Date.AddHours(-5), DateTimeKind.Utc); query = query.Where(l => l.CreatedAt >= f); }
        if (to.HasValue) { var t = DateTime.SpecifyKind(to.Value.Date.AddDays(1).AddHours(-5), DateTimeKind.Utc); query = query.Where(l => l.CreatedAt < t); }
        return query;
    }
}

public class AuditLogViewModel
{
    public string? Admin { get; set; }
    public string? Entity { get; set; }
    public string? Q { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public List<string> Admins { get; set; } = new();
    public List<string> Entities { get; set; } = new();
    public PagedResult<AuditLog> Result { get; set; } = new();
}
