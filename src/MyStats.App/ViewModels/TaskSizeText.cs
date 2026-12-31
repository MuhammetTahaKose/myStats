using MyStats.Domain;

namespace MyStats.App;

/// <summary>Görev büyüklüğünün ekrandaki yazılışı.</summary>
public static class TaskSizeText
{
    /// <summary>"Orta, 25 XP"</summary>
    public static string FormatWithXp(TaskSize size) => $"{Format(size)}, {XpRules.GetTaskXp(size)} XP";

    private static string Format(TaskSize size) => size switch
    {
        TaskSize.Small => "Küçük",
        TaskSize.Medium => "Orta",
        TaskSize.Large => "Büyük",
        _ => throw new ArgumentOutOfRangeException(nameof(size)),
    };
}
