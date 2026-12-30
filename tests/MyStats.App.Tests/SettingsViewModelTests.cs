using MyStats.Domain;

namespace MyStats.App.Tests;

public sealed class SettingsViewModelTests : IDisposable
{
    private readonly TestApp _app = new();

    private SettingsViewModel Settings => _app.Main.Settings;

    [Fact]
    public void Changes_ApplyAtOnceAndSurviveRestart()
    {
        Settings.ShowNotifications = false;
        Settings.ShowMiniTimer = false;
        Settings.UseShortcut = false;
        Settings.BreakMinutes = 15;

        Settings expected = new()
        {
            ShowNotifications = false, ShowMiniTimer = false, UseShortcut = false, BreakMinutes = 15,
        };
        Assert.Equal(expected, _app.Main.SettingsStore.Current);

        _app.Restart();
        Assert.Equal(expected, _app.Main.SettingsStore.Current);
        Assert.Equal(15, Settings.BreakMinutes);
    }

    [Fact]
    public void BreakMinutes_ChangeOpenSummaryAndNextBreak()
    {
        _app.WorkAndEnd(minutes: 25);
        Assert.Equal("5 dk mola", _app.Timer.BreakText);

        Settings.BreakMinutes = 10;
        Assert.Equal("10 dk mola", _app.Timer.BreakText);

        _app.Timer.StartBreakCommand.Execute(null);
        Assert.Equal("10:00", _app.Timer.TimeText);

        Settings.BreakMinutes = 0;
        Assert.Null(_app.Main.SettingsStore.Current.BreakMinutes);
    }

    [Fact]
    public void DailyGoal_ShowsProgressOfToday()
    {
        Assert.Equal(0, _app.Timer.Status.GoalRatio);
        Assert.Equal("Hedef 1 sa, 1 sa kaldı", _app.Timer.Status.GoalText);

        _app.WorkAndEnd(minutes: 15);
        Assert.Equal(0.25, _app.Timer.Status.GoalRatio);
        Assert.Equal("Hedef 1 sa, 45 dk kaldı", _app.Timer.Status.GoalText);

        Settings.GoalText = "10";
        Assert.Equal(1, _app.Timer.Status.GoalRatio);
        Assert.Equal("Hedef 10 dk, tamam", _app.Timer.Status.GoalText);

        // Hedef XP vermez: 15 dakikanın 45 XP'si ve serinin 10 XP'si.
        Assert.Equal(55, _app.ReadNumber("SELECT SUM(amount) FROM xp_events"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("9")]
    [InlineData("721")]
    [InlineData("-60")]
    [InlineData("altmış")]
    public void InvalidGoal_IsExplainedAndNotSaved(string text)
    {
        Settings.GoalText = "90";
        Settings.GoalText = text;

        Assert.NotEqual("", Settings.GoalErrorText);
        Assert.Equal(90, _app.Main.SettingsStore.Current.DailyGoalMinutes);

        Settings.Reload();
        Assert.Equal("90", Settings.GoalText);
        Assert.Equal("", Settings.GoalErrorText);
    }

    [Fact]
    public void StartWithWindows_IsOffUntilChosen()
    {
        Assert.False(Settings.StartWithWindows);

        Settings.StartWithWindows = true;
        Assert.True(_app.AutoStart.IsEnabled);

        _app.AutoStart.IsBlocked = true;
        Settings.StartWithWindows = false;
        Assert.True(Settings.StartWithWindows);
        Assert.Single(_app.Dialogs.Errors);
    }

    [Fact]
    public void FailedSave_KeepsOldSettingAndTellsScreen()
    {
        _app.Execute("CREATE TRIGGER fail_settings BEFORE INSERT ON settings BEGIN SELECT RAISE(ABORT, 'deneme'); END");
        List<string?> notified = [];
        Settings.PropertyChanged += (_, e) => notified.Add(e.PropertyName);

        Settings.UseShortcut = false;

        Assert.True(Settings.UseShortcut);
        Assert.Contains(nameof(SettingsViewModel.UseShortcut), notified);
        Assert.Single(_app.Dialogs.Errors);
    }

    public void Dispose() => _app.Dispose();
}
