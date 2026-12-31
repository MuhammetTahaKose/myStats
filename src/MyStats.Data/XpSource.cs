namespace MyStats.Data;

/// <summary>XP'nin neden verildiği. Aynı kaynağın ikinci kez ödül almasını bu bilgi engeller.</summary>
public record XpSource
{
    internal const string FocusSessionType = "focus_session";
    internal const string StreakType = "streak";
    internal const string TaskType = "task";

    private XpSource(string type, string id)
    {
        Type = type;
        Id = id;
    }

    public string Type { get; }

    public string Id { get; }

    public static XpSource ForSession(Guid sessionId) => new(FocusSessionType, sessionId.ToString());

    public static XpSource ForTask(Guid taskId) => new(TaskType, taskId.ToString());

    /// <summary>Seri ödülünün kaynağı günün kendisidir, bu yüzden günde bir kez verilir.</summary>
    public static XpSource ForStreak(DateOnly day) => new(StreakType, SqlText.FromDay(day));
}
