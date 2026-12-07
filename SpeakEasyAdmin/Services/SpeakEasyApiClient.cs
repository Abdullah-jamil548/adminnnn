namespace SpeakEasyAdmin.Services;

/// <summary>
/// Typed client for the existing FastAPI backend so admin actions (e.g. approving a
/// therapist) notify the mobile apps through the same business logic. Calls are
/// best-effort: the panel still works if the API is unreachable.
/// </summary>
public class SpeakEasyApiClient
{
    private readonly HttpClient _http;
    private readonly ILogger<SpeakEasyApiClient> _logger;

    public SpeakEasyApiClient(HttpClient http, IConfiguration config, ILogger<SpeakEasyApiClient> logger)
    {
        _http = http;
        _logger = logger;
        var baseUrl = config["FastApi:BaseUrl"];
        if (!string.IsNullOrWhiteSpace(baseUrl))
            _http.BaseAddress = new Uri(baseUrl);
    }

    public async Task<bool> NotifyTherapistApprovedAsync(Guid therapistId)
    {
        return await PostAsync($"api/admin/therapists/{therapistId}/approve");
    }

    public async Task<bool> NotifyTherapistRejectedAsync(Guid therapistId, string reason)
    {
        return await PostAsync($"api/admin/therapists/{therapistId}/reject?reason=" +
            Uri.EscapeDataString(reason));
    }

    public async Task<bool> NotifyContentPublishedAsync(Guid contentItemId)
    {
        return await PostAsync($"api/admin/content/{contentItemId}/published");
    }

    public async Task<bool> NotifyUserSuspendedAsync(string userType, Guid userId)
    {
        return await PostAsync($"api/admin/{userType}/{userId}/suspended");
    }

    private async Task<bool> PostAsync(string path)
    {
        try
        {
            if (_http.BaseAddress is null) return false;
            using var response = await _http.PostAsync(path, null);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "FastAPI notification failed for {Path}", path);
            return false;
        }
    }
}
