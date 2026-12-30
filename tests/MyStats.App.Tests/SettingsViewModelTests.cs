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
