namespace MyStats.App.Tests;

/// <summary>Bildirim çıkarılacak anlar.</summary>
public sealed class TimeUpTests : IDisposable
{
    private readonly TestApp _app = new();
    private readonly List<TimerNotice> _notices = [];

    public TimeUpTests() => _app.Timer.TimeUp += _notices.Add;

    [Fact]
    public void SessionTimeUp_NotifiesOnceWithResult()
    {
        _app.Timer.StartCommand.Execute(null);
        _app.Clock.Advance(minutes: 24);
        _app.Timer.Tick();
        Assert.Empty(_notices);

        _app.Clock.Advance(minutes: 1);
        _app.Timer.Tick();
        _app.Timer.Tick();

        // 75 XP seanstan, 10 XP günün ilk seansının serisinden.
        Assert.Equal([new TimerNotice("Seans bitti", "25 dk odak, +85 XP")], _notices);
        Assert.Equal(85, _app.ReadNumber("SELECT SUM(amount) FROM xp_events"));
    }

    [Fact]
    public void SessionWithoutXp_NotifiesOnlyDuration()
    {
        _app.Timer.Duration = DurationChoice.Custom;
        _app.Timer.MinutesText = "5";
        _app.Timer.StartCommand.Execute(null);
        _app.Clock.Advance(minutes: 5);
        _app.Timer.Tick();

        Assert.Equal([new TimerNotice("Seans bitti", "5 dk odak")], _notices);
    }

    [Fact]
    public void EndButton_DoesNotNotify()
    {
        _app.WorkAndEnd(minutes: 10);

        Assert.Empty(_notices);
    }

    [Fact]
    public void BreakTimeUp_NotifiesOnce()
    {
        _app.WorkAndEnd(minutes: 25);
        _app.Timer.StartBreakCommand.Execute(null);
        _app.Clock.Advance(minutes: 5);
        _app.Timer.Tick();
        _app.Timer.Tick();

        Assert.Equal("Mola bitti", Assert.Single(_notices).Title);
    }

    [Fact]
    public void EndBreakButton_DoesNotNotify()
    {
        _app.WorkAndEnd(minutes: 25);
        _app.Timer.StartBreakCommand.Execute(null);
        _app.Timer.EndBreakCommand.Execute(null);

        Assert.Empty(_notices);
    }

    [Fact]
    public void FailedSave_DoesNotSaySessionIsDone()
    {
        _app.Timer.StartCommand.Execute(null);
        _app.BreakXpWriting();
        _app.Clock.Advance(minutes: 25);
        _app.Timer.Tick();

        Assert.Empty(_notices);
        Assert.Single(_app.Dialogs.Errors);
    }

    public void Dispose() => _app.Dispose();
}
