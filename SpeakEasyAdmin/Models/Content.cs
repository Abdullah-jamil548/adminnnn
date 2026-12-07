namespace SpeakEasyAdmin.Models;

public class Sound
{
    public Guid Id { get; set; }
    public string Letter { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string NameUr { get; set; } = string.Empty;
    public string? Ipa { get; set; }
    public string? Description { get; set; }
    public int SortOrder { get; set; }
}

public class ContentItem
{
    public Guid Id { get; set; }
    public Guid SoundId { get; set; }
    public int Level { get; set; }
    public string TextUr { get; set; } = string.Empty;
    public string? Transliteration { get; set; }
    public string? PositionInWord { get; set; }
    public string? AudioUrl { get; set; }
    public string? ExpectedText { get; set; }
    public bool ValidatedByTherapist { get; set; }
    public string Status { get; set; } = "Draft";
    public int Version { get; set; } = 1;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public Sound? Sound { get; set; }
}

public class ContentReview
{
    public Guid Id { get; set; }
    public Guid ContentItemId { get; set; }
    public string Reviewer { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public ContentItem? ContentItem { get; set; }
}

public class PracticeAttempt
{
    public Guid Id { get; set; }
    public Guid ChildId { get; set; }
    public Guid SoundId { get; set; }
    public Guid? ContentItemId { get; set; }
    public int Level { get; set; }
    public decimal Accuracy { get; set; }
    public bool Passed { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public Child? Child { get; set; }
    public Sound? Sound { get; set; }
}
