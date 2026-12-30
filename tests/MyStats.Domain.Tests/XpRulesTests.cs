namespace MyStats.Domain.Tests;

public class XpRulesTests
{
    // Theory: aynı test, her InlineData satırındaki değerlerle bir kez çalışır.
    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 0)]
    [InlineData(9, 0)]
    [InlineData(10, 30)]
    [InlineData(11, 33)]
    [InlineData(25, 75)]
    [InlineData(60, 180)]
    [InlineData(180, 540)]
    public void WorkedMinutes_GiveThreeXpEachFromTenMinutes(int minutes, int expectedXp)
    {
        Assert.Equal(expectedXp, XpRules.GetFocusXp(TimeSpan.FromMinutes(minutes)));
    }

    [Theory]
    [InlineData(TaskSize.Small, 10)]
    [InlineData(TaskSize.Medium, 25)]
    [InlineData(TaskSize.Large, 60)]
    public void Task_GivesXpOfItsSize(TaskSize size, int expectedXp)
    {
        Assert.Equal(expectedXp, XpRules.GetTaskXp(size));
    }

    [Fact]
    public void JustUnderTenMinutes_GivesNoXp()
    {
        // Tick, TimeSpan'in tutabildiği en küçük süredir: saniyenin on milyonda biri.
        TimeSpan justUnder = TimeSpan.FromMinutes(10) - TimeSpan.FromTicks(1);

        Assert.Equal(0, XpRules.GetFocusXp(justUnder));
    }

    [Theory]
    [InlineData(10, 59, 30)]
    [InlineData(24, 59, 72)]
    [InlineData(25, 1, 75)]
    public void UnfinishedMinute_GivesNoXp(int minutes, int seconds, int expectedXp)
    {
        Assert.Equal(expectedXp, XpRules.GetFocusXp(new TimeSpan(0, minutes, seconds)));
    }

    [Theory]
    [InlineData(1, 10)]
    [InlineData(30, 10)]
    [InlineData(31, 11)]
    [InlineData(50, 17)]
    [InlineData(280, 94)]
    public void MinutesForXp_IsTheShortestSessionThatIsEnough(int xp, int expectedMinutes)
    {
        int minutes = XpRules.GetMinutesForXp(xp);

        Assert.Equal(expectedMinutes, minutes);
        Assert.True(XpRules.GetFocusXp(TimeSpan.FromMinutes(minutes)) >= xp);
        Assert.True(XpRules.GetFocusXp(TimeSpan.FromMinutes(minutes - 1)) < xp);
    }

    [Fact]
    public void SessionEndedEarly_GivesXpForWorkedTimeWithoutPauses()
    {
        DateTimeOffset start = new(2026, 1, 1, 14, 0, 0, TimeSpan.Zero);
        FocusSession session = new(TimeSpan.FromMinutes(25), start);

        // 20 dakika geçti, 5 dakikası duraklamaydı: 15 dakika çalışıldı.
        session.Pause(start.AddMinutes(5));
        session.Resume(start.AddMinutes(10));
        session.End(start.AddMinutes(20));

        Assert.Equal(45, XpRules.GetFocusXp(session.GetWorked(session.EndedAt!.Value)));
    }
}
