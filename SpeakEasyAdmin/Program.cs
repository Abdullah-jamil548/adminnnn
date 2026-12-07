using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SpeakEasyAdmin.Data;
using SpeakEasyAdmin.Models;
using SpeakEasyAdmin.Infrastructure;
using SpeakEasyAdmin.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(o =>
{
    o.Filters.Add<AutoValidateAntiforgeryTokenAttribute>();
    o.Filters.Add<PendingCountFilter>();
});

builder.Services.AddHttpContextAccessor();

builder.Services.AddDbContext<AppDbContext>(options =>
{
    var cs = ResolveConnectionString(builder.Configuration);
    options.UseNpgsql(cs, npg => npg.EnableRetryOnFailure(3));
});

builder.Services.AddScoped<IPasswordHasher<AdminUser>, PasswordHasher<AdminUser>>();
builder.Services.AddScoped<AdminAuthService>();
builder.Services.AddScoped<AuditService>();
builder.Services.AddScoped<SettingsService>();
builder.Services.AddHttpClient<SpeakEasyApiClient>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/Denied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("SuperAdminOnly", p => p.RequireRole(AdminRoles.SuperAdmin));
    options.AddPolicy("ContentRoles", p => p.RequireRole(AdminRoles.SuperAdmin, AdminRoles.ContentReviewer));
    options.AddPolicy("SupportRoles", p => p.RequireRole(AdminRoles.SuperAdmin, AdminRoles.SupportAgent));
});

// Behind a hosting proxy (Railway, Render, etc.) TLS ends at the proxy; trust its
// X-Forwarded-* headers so the app knows the original request was HTTPS.
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    o.KnownNetworks.Clear();
    o.KnownProxies.Clear();
});

// Hosts like Railway tell the app which port to use through $PORT.
var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(port))
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

var app = builder.Build();

app.UseForwardedHeaders();

// Make sure the seeded admin account can log in on first run.
using (var scope = app.Services.CreateScope())
{
    try
    {
        var auth = scope.ServiceProvider.GetRequiredService<AdminAuthService>();
        await auth.EnsureSeedAdminUsableAsync(
            builder.Configuration["AdminDefaultPassword"] ?? "Admin@123");
    }
    catch (Exception ex)
    {
        app.Logger.LogWarning(ex, "Could not reach the database on startup; login will fail until the connection string is configured.");
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Dashboard}/{action=Index}/{id?}");

app.Run();

static string ResolveConnectionString(IConfiguration config)
{
    // Prefer the standard Supabase env var, then an explicit connection string.
    var dbUrl = Environment.GetEnvironmentVariable("SUPABASE_DB_URL");
    if (!string.IsNullOrWhiteSpace(dbUrl))
        return dbUrl;

    var cs = config.GetConnectionString("Default");
    if (!string.IsNullOrWhiteSpace(cs) && cs.Contains("Host="))
        return cs;

    // No credentials available: use a local dummy database so the app still boots
    // and the login page explains how to connect.
    return "Host=localhost;Port=5432;Database=speakeasy_admin;Username=postgres;Password=postgres";
}
