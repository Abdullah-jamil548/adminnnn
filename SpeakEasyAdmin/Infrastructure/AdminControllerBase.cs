using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SpeakEasyAdmin.Data;
using SpeakEasyAdmin.Services;

namespace SpeakEasyAdmin.Infrastructure;

[Authorize]
public abstract class AdminControllerBase : Controller
{
    protected readonly AppDbContext Db;
    protected readonly AuditService Audit;

    protected AdminControllerBase(AppDbContext db, AuditService audit)
    {
        Db = db;
        Audit = audit;
    }

    protected string CurrentEmail => User.Email();

    protected void Flash(string message, string kind = "success")
    {
        TempData["Flash"] = message;
        TempData["FlashKind"] = kind;
    }

    /// <summary>Redirects back to the page the form was posted from, or to a fallback action.</summary>
    protected IActionResult BackOr(string action, object? routeValues = null)
    {
        var referer = Request.Headers.Referer.ToString();
        if (!string.IsNullOrEmpty(referer) && Uri.TryCreate(referer, UriKind.Absolute, out var uri)
            && uri.Host == Request.Host.Host)
            return LocalRedirect(uri.PathAndQuery);
        return RedirectToAction(action, routeValues);
    }
}
