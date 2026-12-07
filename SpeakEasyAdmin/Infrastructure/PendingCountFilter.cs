using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using SpeakEasyAdmin.Data;

namespace SpeakEasyAdmin.Infrastructure;

/// <summary>
/// Fills the top-bar notification bell (pending therapist applications) on every
/// signed-in page, not only the dashboard.
/// </summary>
public class PendingCountFilter : IAsyncResultFilter
{
    private readonly AppDbContext _db;
    private readonly ILogger<PendingCountFilter> _logger;

    public PendingCountFilter(AppDbContext db, ILogger<PendingCountFilter> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        if (context.Result is ViewResult view
            && context.HttpContext.User.Identity?.IsAuthenticated == true
            && view.ViewData["PendingCount"] is null)
        {
            try
            {
                view.ViewData["PendingCount"] = await _db.Therapists.CountAsync(t => t.Status == "Pending");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not load pending count");
                view.ViewData["PendingCount"] = 0;
            }
        }
        await next();
    }
}
