namespace MyStats.Domain;

/// <summary>Kullanıcının tercihleri. Hiçbir şey seçilmemişse buradaki varsayılanlar geçerlidir.</summary>
public record Settings
{
    public const int MinDailyGoalMinutes = 10;
    public const int MaxDailyGoalMinutes = 720;

    /// <summary>Seçilebilen mola süreleri, dakika.</summary>
    public static readonly IReadOnlyList<int> BreakChoices = [5, 10, 15];

    public int DailyGoalMinutes { get; init; } = 60;

    /// <summary>Molanın dakikası. null: çalışılan süreye göre önerilir.</summary>
    public int? BreakMinutes { get; init; }

    public bool ShowNotifications { get; init; } = true;

    public bool ShowMiniTimer { get; init; } = true;

    public bool UseShortcut { get; init; } = true;

    public static bool IsValidDailyGoal(int minutes) => minutes is >= MinDailyGoalMinutes and <= MaxDailyGoalMinutes;

    /// <summary>Verilen süre çalışıldıktan sonraki molanın uzunluğu.</summary>
    public TimeSpan GetBreakDuration(TimeSpan worked) =>
        BreakMinutes is { } minutes ? TimeSpan.FromMinutes(minutes) : Break.GetSuggestedDuration(worked);
}
