namespace MyStats.App.Tests;

/// <summary>Tepsi menüsü ve kısayolun kullandığı tek komut.</summary>
public sealed class ToggleTests : IDisposable
{
    private readonly TestApp _app = new();

    [Fact]
    public void Toggle_StartsPausesAndResumes()
    {
        Assert.Equal("Başlat", _app.Timer.ToggleText);
        Assert.Equal("myStats", _app.Timer.TrayText);

        Toggle();
        Assert.Equal(TimerState.Running, _app.Timer.State);
        Assert.Equal("Duraklat", _app.Timer.ToggleText);
        Assert.Equal("25:00, Odak", _app.Timer.TrayText);

        Toggle();
        Assert.Equal(TimerState.Paused, _app.Timer.State);
        Assert.Equal("Sürdür", _app.Timer.ToggleText);
        Assert.Equal("25:00, Duraklatıldı", _app.Timer.TrayText);

        Toggle();
        Assert.Equal(TimerState.Running, _app.Timer.State);
    }

    [Fact]
    public void Toggle_OnSummary_StartsNextSession()
    {
        _app.WorkAndEnd(minutes: 10);
        Assert.Equal("10 dk, Erken bitti", _app.Timer.TrayText);

        Toggle();

        Assert.Equal(TimerState.Running, _app.Timer.State);
        Assert.Null(_app.Timer.Summary);
    }

    [Fact]
    public void Toggle_OnBreak_EndsBreakAndStartsSession()
    {
        _app.WorkAndEnd(minutes: 25);
        _app.Timer.StartBreakCommand.Execute(null);
        Assert.True(_app.Timer.IsActive);

        Toggle();

        Assert.Equal(TimerState.Running, _app.Timer.State);
    }

    [Fact]
    public void Toggle_WithInvalidMinutes_ExplainsWhyItDidNotStart()
    {
        _app.Timer.Duration = DurationChoice.Custom;
        _app.Timer.MinutesText = "abc";

        Toggle();

        Assert.Equal(TimerState.Ready, _app.Timer.State);
        Assert.NotEqual("", _app.Timer.ErrorText);
    }

    [Fact]
    public void Toggle_AfterFailedSave_SavesAgain()
    {
        _app.Timer.StartCommand.Execute(null);
        _app.Clock.Advance(minutes: 10);
        _app.BreakXpWriting();
        _app.Timer.EndCommand.Execute(null);
        Assert.Equal("Bitir", _app.Timer.ToggleText);

        _app.RepairXpWriting();
        Toggle();

        Assert.Equal(TimerState.Summary, _app.Timer.State);
    }

    [Fact]
    public void IsActive_WhileSessionOrBreakExists()
    {
        Assert.False(_app.Timer.IsActive);

        Toggle();
        Assert.True(_app.Timer.IsActive);

        Toggle();
        Assert.True(_app.Timer.IsActive);

        _app.Timer.EndCommand.Execute(null);
        Assert.False(_app.Timer.IsActive);
    }

    private void Toggle() => _app.Timer.ToggleCommand.Execute(null);

    public void Dispose() => _app.Dispose();
}
