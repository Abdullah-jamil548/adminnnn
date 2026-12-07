namespace SpeakEasyAdmin.Infrastructure;

/// <summary>Small view helpers shared by all pages.</summary>
public static class Ui
{
    /// <summary>Maps a status word to the theme's chip colour class.</summary>
    public static string ChipClass(string? status) => (status ?? "").ToLowerInvariant() switch
    {
        "approved" or "active" or "published" or "completed" or "resolved" or "accepted" or "visible" or "processed" or "sent" => "chip-green",
        "pending" or "draft" or "inreview" or "requested" or "scheduled" or "open" or "inprogress" or "inforequested" => "chip-amber",
        "rejected" or "suspended" or "cancelled" or "declined" or "noshow" or "hidden" or "locked" => "chip-red",
        _ => "chip-grey"
    };

    public static readonly IReadOnlyDictionary<int, string> Levels = new Dictionary<int, string>
    {
        [1] = "Words",
        [2] = "Sentences",
        [3] = "Fill in the Blanks",
        [4] = "Poems",
        [5] = "Story"
    };

    public static string LevelName(int level) => Levels.TryGetValue(level, out var n) ? n : $"Level {level}";

    public static string Money(decimal? amount) => amount.HasValue ? $"Rs {amount.Value:N0}" : "—";

    public static string Stars(decimal? rating)
    {
        if (!rating.HasValue) return "—";
        return rating.Value.ToString("0.0");
    }

    public static string Ago(DateTime utc)
    {
        var span = DateTime.UtcNow - utc;
        if (span.TotalMinutes < 1) return "just now";
        if (span.TotalHours < 1) return $"{(int)span.TotalMinutes}m ago";
        if (span.TotalDays < 1) return $"{(int)span.TotalHours}h ago";
        if (span.TotalDays < 30) return $"{(int)span.TotalDays}d ago";
        return utc.ToString("dd MMM yyyy");
    }

    /// <summary>Shows a UTC timestamp in Pakistan time (PKT, UTC+5).</summary>
    public static string Pkt(DateTime utc, string format = "dd MMM yyyy, HH:mm") =>
        DateTime.SpecifyKind(utc, DateTimeKind.Utc).AddHours(5).ToString(format);
}
