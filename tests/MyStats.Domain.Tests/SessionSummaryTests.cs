namespace MyStats.Domain.Tests;

public class SessionSummaryTests
{
    private static readonly DateTimeOffset Start = new(2026, 1, 1, 14, 0, 0, TimeSpan.Zero);

    [Fact]
    public void FirstSessionOfDay_SplitsXpIntoFocusAndStreak()
    {
        SessionSummary summary = SessionSummary.Create(EndSession(workedMinutes: 25), 200, 285);

        Assert.Equal(75, summary.FocusXp);
        Assert.Equal(10, summary.StreakXp);
        Assert.Equal(85, summary.GainedXp);
        Assert.Equal(TimeSpan.FromMinutes(25), summary.Worked);
        Assert.True(summary.IsCompleted);
    }

    [Fact]
    public void LaterSessionOfDay_HasNoStreakXp()
    {
        SessionSummary summary = SessionSummary.Create(EndSession(workedMinutes: 25), 200, 275);

        Assert.Equal(75, summary.GainedXp);
        Assert.Equal(0, summary.StreakXp);
    }

    [Fact]
    public void SessionEndedEarly_IsNotCompleted()
    {
        SessionSummary summary = SessionSummary.Create(EndSession(workedMinutes: 5), 200, 200);

        Assert.False(summary.IsCompleted);
        Assert.Equal(0, summary.GainedXp);
        Assert.Equal(summary.Before, summary.After);
    }

    [Fact]
    public void SameLevel_KeepsOldPartOfBar()
    {
        // 150 XP 3. seviyenin başıdır, seviye 150 XP sürer.
        SessionSummary summary = SessionSummary.Create(EndSession(workedMinutes: 25), 165, 240);

        Assert.False(summary.IsLevelUp);
        Assert.Equal(0.1, summary.OldRatio, precision: 10);
        Assert.Equal(0.6, summary.After.Ratio, precision: 10);
    }

    [Fact]
    public void TaskXp_IsAddedAndTakenBack()
    {
        SessionSummary summary = SessionSummary.Create(EndSession(workedMinutes: 25), 0, 85);

        SessionSummary completed = summary.WithTaskXp(taskXp: 60, totalXp: 145);
        Assert.Equal((60, 145), (completed.TaskXp, completed.GainedXp));
        Assert.Equal(LevelProgress.FromTotalXp(145), completed.After);

        Assert.Equal(summary, completed.WithTaskXp(taskXp: 0, totalXp: 85));
    }

    [Fact]
    public void NewLevel_StartsWithEmptyOldPart()
    {
        SessionSummary summary = SessionSummary.Create(EndSession(workedMinutes: 25), 0, 85);

        Assert.True(summary.IsLevelUp);
        Assert.Equal(1, summary.Before.Level);
        Assert.Equal(2, summary.After.Level);
        Assert.Equal(0, summary.OldRatio);
    }

    [Fact]
    public void RunningSession_HasNoSummary()
    {
        FocusSession session = new(TimeSpan.FromMinutes(25), Start);

        Assert.Throws<ArgumentException>(() => SessionSummary.Create(session, 0, 0));
    }

    private static FocusSession EndSession(int workedMinutes)
    {
        FocusSession session = new(TimeSpan.FromMinutes(25), Start);
        session.End(Start.AddMinutes(workedMinutes));

        return session;
    }
}
