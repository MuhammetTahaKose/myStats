using MyStats.Domain;

namespace MyStats.App.Tests;

/// <summary>Sayaç ekranının davranışı. Düğmeye basmak yerine komutu çalıştırır, ekrana bakmak yerine özelliği okur.</summary>
public class TimerViewModelTests : IDisposable
{
    private readonly TestApp _app = new();

    private TimerViewModel Timer => _app.Timer;

    public void Dispose() => _app.Dispose();

    [Fact]
    public void FirstOpening_IsReadyWithDefaultDuration()
    {
        Assert.Equal(TimerState.Ready, Timer.State);
        Assert.Equal("25:00", Timer.TimeText);
        Assert.Equal(0, Timer.RingProgress);
        Assert.Equal("Seviye 1", Timer.Status.LevelText);
        Assert.False(Timer.HasSession);
    }

    [Fact]
    public void RunningSession_TimeAndRingFollowTheClock()
    {
        Timer.StartCommand.Execute(null);
        _app.Clock.Advance(10);
        Timer.Tick();

        Assert.True(Timer.IsRunning);
        Assert.Equal(("Odak", "15:00"), (Timer.StatusText, Timer.TimeText));
        Assert.Equal(0.4, Timer.RingProgress, precision: 6);
    }

    [Fact]
    public void PausedSession_StopsUntilResumed()
    {
        Timer.StartCommand.Execute(null);
        _app.Clock.Advance(10);
        Timer.PauseCommand.Execute(null);
        _app.Clock.Advance(60);
        Timer.Tick();

        Assert.True(Timer.IsPaused);
        Assert.Equal(("Duraklatıldı", "15:00"), (Timer.StatusText, Timer.TimeText));

        Timer.ResumeCommand.Execute(null);
        _app.Clock.Advance(5);
        Timer.Tick();

        Assert.True(Timer.IsRunning);
        Assert.Equal("10:00", Timer.TimeText);
    }

    [Fact]
    public void ExpiredSession_ShowsSummaryAndAppearsInHistoryOnce()
    {
        Timer.StartCommand.Execute(null);
        _app.Clock.Advance(26);
        Timer.Tick();
        Timer.Tick();

        Assert.True(Timer.IsSummary);
        Assert.Equal(("Tamamlandı", "25 dk", 1), (Timer.StatusText, Timer.TimeText, Timer.RingProgress));
        Assert.Equal(85, Timer.Summary!.GainedXp);
        Assert.Equal("Seviye 2", Timer.Status.LevelText);
        Assert.Equal("25 dk", Assert.Single(_app.History).WorkedText);
    }

    [Fact]
    public void SessionFinished_IsRaisedWhenSummaryIsReady()
    {
        // Pencere bu olayda özetin hareketlerini başlatır, o anda her şey hazır olmalı.
        TimerState? stateAtEvent = null;
        Timer.SessionFinished += _ => stateAtEvent = Timer.Summary == null ? null : Timer.State;

        _app.WorkAndEnd(minutes: 12);

        Assert.Equal(TimerState.Summary, stateAtEvent);
    }

    [Fact]
    public void EndedEarly_ShowsWorkedTime_AndNewSessionReturnsToReady()
    {
        SetCustom("40");
        _app.WorkAndEnd(minutes: 12);

        Assert.Equal(("Erken bitti", "12 dk"), (Timer.StatusText, Timer.TimeText));

        Timer.NewSessionCommand.Execute(null);

        Assert.True(Timer.IsReady);
        Assert.Null(Timer.Summary);
        Assert.Equal(("", "40:00", 0), (Timer.StatusText, Timer.TimeText, Timer.RingProgress));
    }

    [Fact]
    public void SessionUnderOneMinute_ReturnsToReadyWithoutHistory()
    {
        _app.WorkAndEnd(minutes: 0.5);

        Assert.True(Timer.IsReady);
        Assert.Empty(_app.History);
    }

    [Theory]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("181")]
    [InlineData("2,5")]
    [InlineData("-5")]
    [InlineData("abc")]
    public void InvalidMinutes_ShowErrorAndDoNotStart(string text)
    {
        SetCustom(text);
        Assert.Equal("--:--", Timer.TimeText);

        Timer.StartCommand.Execute(null);

        Assert.True(Timer.IsReady);
        Assert.NotEmpty(Timer.ErrorText);
        Assert.Equal(0, _app.ReadNumber("SELECT COUNT(*) FROM focus_sessions"));

        // Düzeltmeye başlayınca hata kaybolur.
        Timer.MinutesText = "30";
        Assert.Equal(("", "30:00"), (Timer.ErrorText, Timer.TimeText));
    }

    [Theory]
    [InlineData(DurationChoice.Short, "25:00")]
    [InlineData(DurationChoice.Medium, "50:00")]
    [InlineData(DurationChoice.Long, "90:00")]
    public void PresetDuration_ChangesTimeAtOnce_AndIsKeptAfterSession(DurationChoice choice, string time)
    {
        Timer.Duration = choice;
        Assert.Equal(time, Timer.TimeText);

        _app.WorkAndEnd(minutes: 5);
        Timer.NewSessionCommand.Execute(null);

        Assert.Equal((choice, time), (Timer.Duration, Timer.TimeText));
    }

    [Fact]
    public void ChoosingPreset_ClearsErrorOfCustomDuration()
    {
        SetCustom("0");
        Timer.StartCommand.Execute(null);
        Assert.NotEmpty(Timer.ErrorText);

        Timer.Duration = DurationChoice.Medium;
        Assert.Equal(("", "50:00"), (Timer.ErrorText, Timer.TimeText));

        Timer.StartCommand.Execute(null);
        Assert.True(Timer.IsRunning);
    }

    [Theory]
    [InlineData("1", "01:00")]
    [InlineData("180", "180:00")]
    public void CustomDuration_AcceptsLimits(string text, string time)
    {
        SetCustom(text);
        Timer.StartCommand.Execute(null);

        Assert.Equal((true, time), (Timer.IsRunning, Timer.TimeText));
    }

    [Fact]
    public void RestartedApp_ContinuesRunningAndPausedSession()
    {
        Timer.StartCommand.Execute(null);
        _app.Clock.Advance(10);
        _app.Restart();

        Assert.True(Timer.IsRunning);
        Assert.Equal("15:00", Timer.TimeText);

        Timer.PauseCommand.Execute(null);
        _app.Clock.Advance(100);
        _app.Restart();

        Assert.True(Timer.IsPaused);
        Assert.Equal("15:00", Timer.TimeText);
    }

    [Fact]
    public void SessionExpiredWhileClosed_ShowsSummaryAfterRestart()
    {
        Timer.StartCommand.Execute(null);
        _app.Clock.Advance(300);
        _app.Restart();

        Assert.True(Timer.IsSummary);
        Assert.Equal("25 dk", Timer.TimeText);
        Assert.Single(_app.History);
    }

    [Theory]
    [InlineData(12)]
    [InlineData(30)]
    public void SaveFailure_KeepsSessionAndEndButtonRetries(double minutes)
    {
        Timer.StartCommand.Execute(null);
        _app.BreakXpWriting();
        _app.Clock.Advance(minutes);
        Timer.EndCommand.Execute(null);
        Timer.Tick();

        Assert.Equal((TimerState.SaveFailed, "Kaydedilemedi"), (Timer.State, Timer.StatusText));
        Assert.True(Timer.HasSession);
        Assert.Contains("deneme hatası", Assert.Single(_app.Dialogs.Errors));
        Assert.Empty(_app.History);

        _app.RepairXpWriting();
        _app.Clock.Advance(5);
        Timer.EndCommand.Execute(null);

        // Beklerken geçen 5 dakika çalışma sayılmaz.
        Assert.True(Timer.IsSummary);
        Assert.Equal(Math.Min((int)minutes, 25) * 3 + 10, Timer.Summary!.GainedXp);
        Assert.Single(_app.History);
    }

    [Fact]
    public void ChangedProperties_AreAnnouncedToTheScreen()
    {
        List<string?> names = [];
        Timer.PropertyChanged += (_, e) => names.Add(e.PropertyName);

        Timer.StartCommand.Execute(null);

        Assert.Contains(nameof(Timer.State), names);
        Assert.Contains(nameof(Timer.IsRunning), names);
        Assert.Contains(nameof(Timer.IsReady), names);
        Assert.Contains(nameof(Timer.StatusText), names);

        // Değişmeyen değer için ekran boşuna yenilenmez.
        names.Clear();
        Timer.Tick();
        Assert.Empty(names);
    }

    private void SetCustom(string minutes)
    {
        Timer.Duration = DurationChoice.Custom;
        Timer.MinutesText = minutes;
    }

    [Fact]
    public void NewDay_RefreshesStreak()
    {
        _app.WorkAndEnd(minutes: 10);
        Timer.NewSessionCommand.Execute(null);
        Assert.Equal("Bugün tamam", Timer.Status.StreakNote);

        _app.Clock.Advance(24 * 60);
        Timer.CheckDay();

        Assert.Equal(("1 gün", ""), (Timer.Status.StreakText, Timer.Status.StreakNote));
        Assert.Equal("0 dk", Timer.Status.TodayFocusText);
    }

    [Fact]
    public void Today_FollowsSessionsAndTasks()
    {
        Assert.Equal(("0 dk", "0"), (Timer.Status.TodayFocusText, Timer.Status.TodayTasksText));

        // 10 dakikadan kısa seans XP vermez ama çalışılan süreye yazılır.
        _app.WorkAndEnd(minutes: 5);
        Timer.NewSessionCommand.Execute(null);
        Assert.Equal("5 dk", Timer.Status.TodayFocusText);

        TaskItem task = _app.AddTask("Ödev", TaskSize.Small);
        _app.Tasks.ToggleCommand.Execute(task);
        Assert.Equal("1", Timer.Status.TodayTasksText);

        _app.Tasks.ToggleCommand.Execute(task);
        Assert.Equal("0", Timer.Status.TodayTasksText);
    }
}
