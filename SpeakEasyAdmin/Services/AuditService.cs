using System.Security.Claims;
using SpeakEasyAdmin.Data;
using SpeakEasyAdmin.Models;

namespace SpeakEasyAdmin.Services;

public class AuditService
{
    private readonly AppDbContext _db;
    private readonly IHttpContextAccessor _http;

    public AuditService(AppDbContext db, IHttpContextAccessor http)
    {
        _db = db;
        _http = http;
    }

    public async Task LogAsync(string action, string entity, string? entityId = null, string? details = null)
    {
        var email = _http.HttpContext?.User.FindFirstValue(ClaimTypes.Email) ?? "system";
        _db.AuditLogs.Add(new AuditLog
        {
            AdminEmail = email,
            Action = action,
            Entity = entity,
            EntityId = entityId,
            Details = details
        });
        await _db.SaveChangesAsync();
    }
}
