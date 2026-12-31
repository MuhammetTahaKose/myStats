namespace MyStats.Domain.Tests;

public class UserTaskTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 14, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_TrimsTitleAndStartsOpen()
    {
        UserTask task = UserTask.Create("  Ödev  ", TaskSize.Large);

        Assert.Equal("Ödev", task.Title);
        Assert.Equal(TaskSize.Large, task.Size);
        Assert.False(task.IsCompleted);
        Assert.NotEqual(task.Id, UserTask.Create("Ödev", TaskSize.Large).Id);
    }

    [Theory]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData("a", true)]
    public void Title_MustNotBeEmpty(string title, bool isValid)
    {
        Assert.Equal(isValid, UserTask.IsValidTitle(title));

        if (!isValid)
        {
            Assert.Throws<ArgumentException>(() => UserTask.Create(title, TaskSize.Small));
        }
    }

    [Fact]
    public void Title_LengthLimitIgnoresOuterSpaces()
    {
        string longest = new('a', UserTask.MaxTitleLength);

        Assert.Equal(longest, UserTask.Create($" {longest} ", TaskSize.Small).Title);
        Assert.Throws<ArgumentException>(() => UserTask.Create(longest + "a", TaskSize.Small));
    }

    [Fact]
    public void Edit_ReturnsChangedCopyWithSameId()
    {
        UserTask task = UserTask.Create("Eski", TaskSize.Small);

        UserTask edited = task.Edit(" Yeni ", TaskSize.Medium);

        Assert.Equal((task.Id, "Yeni", TaskSize.Medium), (edited.Id, edited.Title, edited.Size));
        Assert.Equal("Eski", task.Title);
    }

    [Fact]
    public void Edit_InvalidTitleOrCompletedTask_Throws()
    {
        UserTask task = UserTask.Create("Ödev", TaskSize.Small);

        Assert.Throws<ArgumentException>(() => task.Edit(" ", TaskSize.Small));
        Assert.Throws<InvalidOperationException>(() => task.Complete(Now).Edit("Yeni", TaskSize.Large));
    }

    [Fact]
    public void Complete_Twice_KeepsFirstMoment()
    {
        UserTask completed = UserTask.Create("Ödev", TaskSize.Small).Complete(Now);

        Assert.Equal(Now, completed.Complete(Now.AddHours(1)).CompletedAt);
    }

    [Fact]
    public void Reopen_MakesTaskOpenAgain()
    {
        UserTask task = UserTask.Create("Ödev", TaskSize.Small);

        Assert.Equal(task, task.Complete(Now).Reopen());
    }
}
