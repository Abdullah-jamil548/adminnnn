using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SpeakEasyAdmin.Controllers;

/// <summary>Friendly error page used outside Development (see UseExceptionHandler in Program.cs).</summary>
[AllowAnonymous]
[Route("Error")]
[IgnoreAntiforgeryToken]
public class ErrorController : Controller
{
    [Route("")]
    public IActionResult Index()
    {
        Response.StatusCode = 500;
        return View("~/Views/Shared/Error.cshtml");
    }
}
