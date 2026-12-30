namespace MyStats.Domain.Tests;

public class BreakTests
{
    private static readonly DateTimeOffset Start = new(2026, 1, 1, 14, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(1, 5)]
    [InlineData(49.99, 5)]
    [InlineData(50, 10)]
    [InlineData(89.99, 10)]
    [InlineData(90, 15)]
    [InlineData(180, 15)]
    public void SuggestedDuration_DependsOnWorkedTime(double workedMinutes, int breakMinutes)
    {
        Assert.Equal(
            TimeSpan.FromMinutes(breakMinutes),
            Break.GetSuggestedDuration(TimeSpan.FromMinutes(workedMinutes)));
    }

    [Theory]
    [InlineData(-10, 5, 0)]
    [InlineData(0, 5, 0)]
    [InlineData(2, 3, 0.4)]
    [InlineData(5, 0, 1)]
    [InlineData(60, 0, 1)]
    public void Remaining_ComesFromTimestamps(double passedMinutes, double remainingMinutes, double progress)
    {
        Break pause = new(TimeSpan.FromMinutes(5), Start);
        DateTimeOffset now = Start.AddMinutes(passedMinutes);

        Assert.Equal(TimeSpan.FromMinutes(remainingMinutes), pause.GetRemaining(now));
        Assert.Equal(progress, pause.GetProgress(now), precision: 10);
        Assert.Equal(remainingMinutes == 0, pause.IsFinished(now));
    }
}
