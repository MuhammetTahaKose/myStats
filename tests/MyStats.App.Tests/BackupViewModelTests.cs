using System.IO;
using MyStats.Domain;

namespace MyStats.App.Tests;

public sealed class BackupViewModelTests : IDisposable
{
    private readonly TestApp _app = new();
    private bool _isRestored;

    public BackupViewModelTests()
    {
        _app.Dialogs.ChosenPath = _app.PathOf("yedek.db");
        _app.Main.Backup.Restored += () => _isRestored = true;
    }

    [Fact]
    public void Restore_BringsBackSessionsTasksXpAndSettings()
    {
        _app.WorkAndEnd(minutes: 25);
        _app.AddTask("Ödev", TaskSize.Small);
        _app.Main.Settings.GoalText = "90";
        int xp = _app.ReadNumber("SELECT SUM(amount) FROM xp_events");
        BackUp();
        Assert.Equal("myStats-yedek-2026-01-01.db", _app.Dialogs.SuggestedName);
        Assert.Equal("Yedek alındı: yedek.db", _app.Main.Backup.ResultText);

        _app.WorkAndEnd(minutes: 50);
        _app.AddTask("Rapor", TaskSize.Large);
        _app.Main.Settings.GoalText = "30";
        Restore();
        Assert.True(_isRestored);
        _app.Restart();

        Assert.Single(_app.History);
        Assert.Equal("Ödev", Assert.Single(_app.Tasks.Items).Title);
        Assert.Equal(xp, _app.ReadNumber("SELECT SUM(amount) FROM xp_events"));
        Assert.Equal(90, _app.Main.SettingsStore.Current.DailyGoalMinutes);
        Assert.Empty(_app.Dialogs.Errors);
    }

    [Fact]
    public void Restore_UnlessConfirmed_ChangesNothing()
    {
        BackUp();
        _app.WorkAndEnd(minutes: 25);
        _app.Dialogs.Answer = false;

        Restore();

        Assert.False(_isRestored);
        Assert.Single(_app.History);
    }

    [Fact]
    public void WrongFile_IsExplainedAndChangesNothing()
    {
        _app.WorkAndEnd(minutes: 25);
        File.WriteAllText(_app.Dialogs.ChosenPath!, "Bu bir veritabanı değil. " + new string('x', 5000));

        Restore();

        Assert.False(_isRestored);
        Assert.Contains("bozuk", Assert.Single(_app.Dialogs.Errors));
        Assert.Single(_app.History);
    }

    [Fact]
    public void RunningSession_BlocksBothButtons()
    {
        _app.Timer.StartCommand.Execute(null);

        BackUp();
        Restore();

        Assert.Equal(2, _app.Dialogs.Errors.Count);
        Assert.False(File.Exists(_app.Dialogs.ChosenPath));
        Assert.False(_isRestored);
    }

    [Fact]
    public void SessionStartedWhileChoosingFile_BlocksRestore()
    {
        BackUp();
        _app.Dialogs.WhileChoosing = () => _app.Timer.ToggleCommand.Execute(null);

        Restore();

        Assert.False(_isRestored);
        Assert.True(_app.Timer.IsRunning);
        Assert.Single(_app.Dialogs.Errors);
    }

    public void Dispose() => _app.Dispose();

    private void BackUp() => _app.Main.Backup.BackUpCommand.Execute(null);

    private void Restore() => _app.Main.Backup.RestoreCommand.Execute(null);
}
