using Microsoft.EntityFrameworkCore;
using SpeakEasyAdmin.Data;
using SpeakEasyAdmin.Models;

namespace SpeakEasyAdmin.Services;

/// <summary>Reads and writes the key/value rows in app_settings.</summary>
public class SettingsService
{
    private readonly AppDbContext _db;

    public SettingsService(AppDbContext db) => _db = db;

    public async Task<Dictionary<string, string>> GetAsync(IEnumerable<string> keys)
    {
        var list = keys.ToList();
        return await _db.AppSettings.AsNoTracking()
            .Where(s => list.Contains(s.Key))
            .ToDictionaryAsync(s => s.Key, s => s.Value);
    }

    /// <summary>Saves values and returns the keys whose value actually changed.</summary>
    public async Task<List<string>> SaveAsync(IDictionary<string, string> values)
    {
        var keys = values.Keys.ToList();
        var existing = await _db.AppSettings.Where(s => keys.Contains(s.Key)).ToDictionaryAsync(s => s.Key);
        var changed = new List<string>();
        foreach (var (key, raw) in values)
        {
            var value = raw ?? "";
            if (existing.TryGetValue(key, out var row))
            {
                if (row.Value == value) continue;
                row.Value = value;
                row.UpdatedAt = DateTime.UtcNow;
            }
            else
            {
                _db.AppSettings.Add(new AppSetting { Key = key, Value = value, UpdatedAt = DateTime.UtcNow });
            }
            changed.Add(key);
        }
        await _db.SaveChangesAsync();
        return changed;
    }
}
