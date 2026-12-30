using MyStats.Domain;

namespace MyStats.App.Tests;

public class TasksViewModelTests : IDisposable
{
    private readonly TestApp _app = new();

    private TasksViewModel Tasks => _app.Tasks;

    public void Dispose() => _app.Dispose();

    [Fact]
    public void Add_PutsTaskOnTopAndClearsForm()
    {
        Add("Eski", TaskSize.Small);
        Add("  Yeni  ", TaskSize.Large);

        Assert.Equal(["Yeni", "Eski"], Tasks.Items.Select(item => item.Title));
        Assert.Equal("Büyük, 60 XP", Tasks.Items[0].SizeText);
        Assert.Equal("", Tasks.TitleText);

        _app.Restart();
        Assert.Equal(["Yeni", "Eski"], Tasks.Items.Select(item => item.Title));
    }

    [Fact]
    public void InvalidTitle_ShowsErrorAndKeepsText()
    {
        Tasks.SaveCommand.Execute(null);
        Assert.True(Tasks.HasError);

        string tooLong = new('a', UserTask.MaxTitleLength + 1);
        Tasks.TitleText = tooLong;
        Assert.False(Tasks.HasError);

        Tasks.SaveCommand.Execute(null);

        Assert.Contains("80", Tasks.HintText);
        Assert.Equal(tooLong, Tasks.TitleText);
        Assert.Empty(Tasks.Items);
    }

    [Fact]
    public void Edit_ChangesTaskInPlace()
    {
        TaskItem item = Add("Eski", TaskSize.Small);

        Tasks.EditCommand.Execute(item);
        Assert.Equal((true, "Kaydet", "Eski", TaskSize.Small), (Tasks.IsEditing, Tasks.SaveText, Tasks.TitleText, Tasks.Size));

        Tasks.TitleText = "Yeni";
        Tasks.Size = TaskSize.Medium;
        Tasks.SaveCommand.Execute(null);

        Assert.Same(item, Assert.Single(Tasks.Items));
        Assert.Equal(("Yeni", "Orta, 25 XP"), (item.Title, item.SizeText));
        Assert.Equal((false, "Ekle", ""), (Tasks.IsEditing, Tasks.SaveText, Tasks.TitleText));
        Assert.Equal(1, _app.ReadNumber("SELECT COUNT(*) FROM tasks WHERE title = 'Yeni' AND size = 'medium'"));
    }

    [Fact]
    public void Edit_StillWorksAfterListIsReloaded()
    {
        Tasks.EditCommand.Execute(Add("Eski", TaskSize.Small));
        Tasks.TitleText = "Yeni";

        // Kullanıcı Sayaç ekranına gidip geri geldi.
        Tasks.Reload();
        Tasks.SaveCommand.Execute(null);

        Assert.Equal("Yeni", Assert.Single(Tasks.Items).Title);
    }

    [Fact]
    public void CancelEdit_KeepsTask()
    {
        TaskItem item = Add("Eski", TaskSize.Small);
        Tasks.EditCommand.Execute(item);
        Tasks.TitleText = "Yeni";

        Tasks.CancelEditCommand.Execute(null);

        Assert.Equal(("Eski", "", false), (item.Title, Tasks.TitleText, Tasks.IsEditing));
    }

    [Fact]
    public void Toggle_CompletesAndReopens_LevelFollows()
    {
        TaskItem item = Add("Proje", TaskSize.Large);

        Tasks.ToggleCommand.Execute(item);

        Assert.True(item.IsCompleted);
        Assert.Equal(("Seviye 2", "10 / 100 XP"), (_app.Timer.Status.LevelText, _app.Timer.Status.XpText));

        Tasks.ToggleCommand.Execute(item);

        Assert.False(item.IsCompleted);
        Assert.Equal(("Seviye 1", "0 / 50 XP"), (_app.Timer.Status.LevelText, _app.Timer.Status.XpText));
    }

    [Fact]
    public void CompletedTask_MovesToBottomWhenListIsReloaded()
    {
        TaskItem first = Add("Önce", TaskSize.Small);
        TaskItem second = Add("Sonra", TaskSize.Small);

        Tasks.ToggleCommand.Execute(second);
        Assert.Equal([second, first], Tasks.Items);

        Tasks.Reload();
        Assert.Equal(["Önce", "Sonra"], Tasks.Items.Select(item => item.Title));
    }

    [Fact]
    public void Delete_AsksFirst()
    {
        TaskItem item = Add("Silinecek", TaskSize.Small);

        _app.Dialogs.Answer = false;
        Tasks.DeleteCommand.Execute(item);
        Assert.Single(Tasks.Items);

        _app.Dialogs.Answer = true;
        Tasks.DeleteCommand.Execute(item);
        Assert.Empty(Tasks.Items);
        Assert.All(_app.Dialogs.Questions, question => Assert.Contains("Silinecek", question));
    }

    [Fact]
    public void DeletingCompletedTask_KeepsXp()
    {
        TaskItem item = Add("Bitti", TaskSize.Medium);
        Tasks.ToggleCommand.Execute(item);

        Tasks.DeleteCommand.Execute(item);

        Assert.Equal("25 / 50 XP", _app.Timer.Status.XpText);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CompletingOrDeletingEditedTask_ClosesForm(bool isDeleted)
    {
        TaskItem item = Add("Düzenlenen", TaskSize.Small);
        Tasks.EditCommand.Execute(item);

        (isDeleted ? Tasks.DeleteCommand : Tasks.ToggleCommand).Execute(item);

        Assert.Equal((false, ""), (Tasks.IsEditing, Tasks.TitleText));
    }

    [Fact]
    public void SaveFailure_LeavesTaskAndFormUnchanged()
    {
        TaskItem item = Add("Ödev", TaskSize.Small);
        _app.BreakXpWriting();

        Tasks.ToggleCommand.Execute(item);

        Assert.False(item.IsCompleted);
        Assert.Single(_app.Dialogs.Errors);

        _app.Execute("DROP TABLE xp_events; ALTER TABLE tasks RENAME TO lost;");
        Tasks.TitleText = "Yeni görev";
        Tasks.SaveCommand.Execute(null);

        Assert.Equal("Yeni görev", Tasks.TitleText);
        Assert.Single(Tasks.Items);
    }

    private TaskItem Add(string title, TaskSize size)
    {
        _app.Clock.Advance(minutes: 1);
        Tasks.TitleText = title;
        Tasks.Size = size;
        Tasks.SaveCommand.Execute(null);

        return Tasks.Items[0];
    }
}
