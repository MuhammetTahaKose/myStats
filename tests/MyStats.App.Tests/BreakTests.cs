namespace MyStats.App.Tests;

public class BreakTests : IDisposable
{
    private readonly TestApp _app = new();

    private TimerViewModel Timer => _app.Timer;

    public void Dispose() => _app.Dispose();

    [Fact]
    public void Break_RunsFromSummaryAndLeavesScreenReady()
    {
        StartBreak();

        Assert.True(Timer.IsOnBreak);
        Assert.Null(Timer.Summary);
        Assert.Equal(("Mola", "05:00"), (Timer.StatusText, Timer.TimeText));

        _app.Clock.Advance(2);
        Timer.Tick();
        Assert.Equal("03:00", Timer.TimeText);
        Assert.Equal(0.4, Timer.RingProgress, precision: 10);

        _app.Clock.Advance(3);
        Timer.Tick();

        // Yeni seans kendiliğinden başlamaz.
        Assert.True(Timer.IsReady);
        Assert.Equal(("Mola bitti", "25:00", 0), (Timer.StatusText, Timer.TimeText, Timer.RingProgress));

        Timer.StartCommand.Execute(null);
        Timer.EndCommand.Execute(null);
        Assert.Equal((true, ""), (Timer.IsReady, Timer.StatusText));
    }

    [Fact]
    public void Break_CanEndEarly()
    {
        StartBreak();
        _app.Clock.Advance(1);

        Timer.EndBreakCommand.Execute(null);

        Assert.Equal((true, ""), (Timer.IsReady, Timer.StatusText));
    }

    [Fact]
    public void LongSession_SuggestsLongerBreak()
    {
        Timer.Duration = DurationChoice.Long;
        _app.WorkAndEnd(minutes: 90);

        Assert.Equal("15 dk mola", Timer.BreakText);
    }

    [Fact]
    public void Break_IsNotSaved()
    {
        StartBreak();
        _app.Clock.Advance(10);
        Timer.Tick();

        Assert.Single(_app.History);
        Assert.Equal(1, _app.ReadNumber("SELECT COUNT(*) FROM focus_sessions"));
        Assert.Equal(85, _app.ReadNumber("SELECT SUM(amount) FROM xp_events"));
    }

    [Fact]
    public void Break_IsForgottenWhenAppCloses()
    {
        StartBreak();
        _app.Restart();

        Assert.True(Timer.IsReady);
    }

    [Fact]
    public void Break_StartsOnlyFromSummary()
    {
        Timer.StartBreakCommand.Execute(null);
        Assert.True(Timer.IsReady);

        Timer.StartCommand.Execute(null);
        Timer.StartBreakCommand.Execute(null);
        Assert.True(Timer.IsRunning);
    }

    private void StartBreak()
    {
        _app.WorkAndEnd(minutes: 25);
        Timer.StartBreakCommand.Execute(null);
    }
}
