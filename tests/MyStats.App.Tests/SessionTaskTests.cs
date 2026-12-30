using MyStats.Domain;

namespace MyStats.App.Tests;

/// <summary>Sayaç ile görevlerin birlikte davranışı: seçme, seans sırasında gösterme ve özette tamamlama.</summary>
public class SessionTaskTests : IDisposable
{
    private readonly TestApp _app = new();

    private TimerViewModel Timer => _app.Timer;

    public void Dispose() => _app.Dispose();

    [Fact]
    public void Choices_AreOpenTasksAfterNone()
    {
        TaskItem done = _app.AddTask("Biten", TaskSize.Small);
        _app.AddTask("Açık", TaskSize.Small);
        _app.Tasks.ToggleCommand.Execute(done);

        Assert.Equal(["Görevsiz", "Açık"], Timer.TaskChoices.Select(choice => choice.Title));
        Assert.Equal(TaskChoice.None, Timer.SelectedTask);
    }

    [Fact]
    public void Session_CarriesTaskThroughRestartIntoHistory()
    {
        _app.AddTask("Ödev", TaskSize.Small);
        Select("Ödev");
        Timer.StartCommand.Execute(null);
        Assert.Equal("Ödev", Timer.SessionTaskTitle);

        _app.Restart();
        Assert.Equal("Ödev", Timer.SessionTaskTitle);

        _app.Clock.Advance(25);
        Timer.Tick();

        Assert.Equal("Ödev", Timer.SummaryTask!.Title);
        Assert.Equal("Ödev", Assert.Single(_app.History).Title);
    }

    [Fact]
    public void SessionWithoutTask_ShowsNoTask()
    {
        _app.AddTask("Ödev", TaskSize.Small);
        _app.WorkAndEnd(minutes: 25);

        Assert.Equal("", Timer.SessionTaskTitle);
        Assert.Null(Timer.SummaryTask);
        Assert.DoesNotContain("Ödev", Assert.Single(_app.History).Title);
    }

    [Fact]
    public void CompletingInSummary_AddsTaskXp_AndUndoTakesItBack()
    {
        StartAndFinish("Proje", TaskSize.Large);
        SessionSummary before = Timer.Summary!;
        Assert.Equal(85, before.GainedXp);

        Timer.ToggleTaskCommand.Execute(null);

        Assert.True(Timer.SummaryTask!.IsCompleted);
        Assert.Equal(145, Timer.Summary!.GainedXp);
        Assert.Equal("Odak 75, günün serisi 10, görev 60", Timer.Status.RewardText);
        Assert.Equal(145, TotalXp);

        Timer.ToggleTaskCommand.Execute(null);

        Assert.False(Timer.SummaryTask!.IsCompleted);
        Assert.Equal(before, Timer.Summary);
        Assert.Equal("Odak 75, günün serisi 10", Timer.Status.RewardText);
        Assert.Equal(85, TotalXp);
    }

    [Fact]
    public void ShortSession_StillRewardsTask()
    {
        StartAndFinish("Kısa iş", TaskSize.Small, minutes: 5);
        Timer.ToggleTaskCommand.Execute(null);

        Assert.Equal(("Görev 10", 10), (Timer.Status.RewardText, Timer.Summary!.GainedXp));
    }

    [Fact]
    public void Selection_IsKeptUntilTaskIsCompleted()
    {
        StartAndFinish("Ödev", TaskSize.Small);
        Assert.Equal("Ödev", Timer.SelectedTask.Title);

        Timer.ToggleTaskCommand.Execute(null);
        Assert.Equal(TaskChoice.None, Timer.SelectedTask);

        Timer.ToggleTaskCommand.Execute(null);
        Assert.Equal("Ödev", Timer.SelectedTask.Title);

        Timer.NewSessionCommand.Execute(null);
        Assert.Null(Timer.SummaryTask);
        Assert.Equal("Ödev", Timer.SelectedTask.Title);
    }

    [Fact]
    public void ChangesInTasksScreen_ReachOpenSummary()
    {
        TaskItem item = _app.AddTask("Ödev", TaskSize.Small);
        Select("Ödev");
        _app.WorkAndEnd(minutes: 25);

        _app.Tasks.ToggleCommand.Execute(item);
        Assert.True(Timer.SummaryTask!.IsCompleted);
        Assert.Equal(95, Timer.Summary!.GainedXp);

        // Silinen görevin XP'si kalır, özetteki toplam da değişmez.
        _app.Tasks.DeleteCommand.Execute(item);
        Assert.Null(Timer.SummaryTask);
        Assert.Equal(95, Timer.Summary!.GainedXp);
        Assert.Equal(95, TotalXp);
    }

    [Fact]
    public void TaskChangedWhilePaused_IsFollowed()
    {
        TaskItem item = _app.AddTask("Eski", TaskSize.Small);
        Select("Eski");
        Timer.StartCommand.Execute(null);
        _app.Clock.Advance(5);
        Timer.PauseCommand.Execute(null);

        _app.Tasks.EditCommand.Execute(item);
        _app.Tasks.TitleText = "Yeni";
        _app.Tasks.SaveCommand.Execute(null);
        Assert.Equal(("Yeni", "Yeni"), (Timer.SessionTaskTitle, Timer.SelectedTask.Title));

        // Seans bitmeden tamamlanan görev özette bir daha sorulmaz ve XP'si seansa yazılmaz.
        _app.Tasks.ToggleCommand.Execute(item);
        Timer.EndCommand.Execute(null);
        Assert.Null(Timer.SummaryTask);
        Assert.Equal(0, Timer.Summary!.GainedXp);
    }

    [Fact]
    public void SaveFailure_LeavesSummaryUnchanged()
    {
        StartAndFinish("Ödev", TaskSize.Small);
        SessionSummary before = Timer.Summary!;
        _app.BreakXpWriting();

        Timer.ToggleTaskCommand.Execute(null);

        Assert.False(Timer.SummaryTask!.IsCompleted);
        Assert.Equal(before, Timer.Summary);
        Assert.Single(_app.Dialogs.Errors);
    }

    private int TotalXp => _app.ReadNumber("SELECT SUM(amount) FROM xp_events");

    private void StartAndFinish(string title, TaskSize size, double minutes = 25)
    {
        _app.AddTask(title, size);
        Select(title);
        _app.WorkAndEnd(minutes);
    }

    private void Select(string title) => Timer.SelectedTask = Timer.TaskChoices.Single(choice => choice.Title == title);
}
