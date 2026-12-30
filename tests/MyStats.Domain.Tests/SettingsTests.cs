namespace MyStats.Domain.Tests;

public class SettingsTests
{
    [Theory]
    [InlineData(null, 25, 5)]
    [InlineData(null, 90, 15)]
    [InlineData(10, 25, 10)]
    [InlineData(5, 90, 5)]
    public void BreakDuration_IsChosenOrSuggested(int? chosen, int workedMinutes, int expectedMinutes)
    {
        Settings settings = new() { BreakMinutes = chosen };

        Assert.Equal(
            TimeSpan.FromMinutes(expectedMinutes),
            settings.GetBreakDuration(TimeSpan.FromMinutes(workedMinutes)));
    }

    [Theory]
    [InlineData(9, false)]
    [InlineData(10, true)]
    [InlineData(720, true)]
    [InlineData(721, false)]
    public void DailyGoal_HasLimits(int minutes, bool expected)
    {
        Assert.Equal(expected, Settings.IsValidDailyGoal(minutes));
    }
}
