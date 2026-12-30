using System.Globalization;
using Microsoft.Data.Sqlite;
using MyStats.Domain;

namespace MyStats.Data.Tests;

public class TaskRepositoryTests : IDisposable
{
    private static readonly DateTimeOffset Start =
        new DateTimeOffset(2026, 1, 1, 14, 0, 0, TimeSpan.Zero).AddTicks(1234567);

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "myStats-test-" + Guid.NewGuid());
    private readonly Database _database;
    private readonly TaskRepository _repository;

    public TaskRepositoryTests()
    {
        _database = new Database(Path.Combine(_folder, "test.db"));
        _database.Prepare();
        _repository = new TaskRepository(_database);
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Theory]
    [InlineData(TaskSize.Small)]
    [InlineData(TaskSize.Medium)]
    [InlineData(TaskSize.Large)]
    public void AddedTask_IsReadBackUnchanged(TaskSize size)
    {
        UserTask task = Add("Çalışma: ağaçlar'ı bitir", size, minute: 0);

        // record'larda eşitlik, bütün değerlerin eşitliğidir.
        Assert.Equal(task, Assert.Single(_repository.GetAll()));
    }

    [Fact]
    public void Update_ChangesOnlyGivenTask()
    {
        UserTask other = Add("Diğer", TaskSize.Small, minute: 0);
        UserTask task = Add("Eski", TaskSize.Small, minute: 1);

        UserTask changed = task.Edit("Yeni", TaskSize.Large).Complete(At(5));
        _repository.Update(changed, At(5));

        Assert.Equal([other, changed], _repository.GetAll());
        Assert.Equal(1, Count("created_at < updated_at"));
    }

    [Fact]
    public void Update_UnknownOrDeletedTask_Throws()
    {
        UserTask neverAdded = UserTask.Create("Yok", TaskSize.Small);
        UserTask deleted = Add("Silinecek", TaskSize.Small, minute: 0);
        _repository.Delete(deleted.Id, At(1));

        Assert.Throws<InvalidOperationException>(() => _repository.Update(neverAdded, Start));
        Assert.Throws<InvalidOperationException>(() => _repository.Update(deleted, Start));
    }

    [Fact]
    public void Delete_HidesTaskButKeepsRow()
    {
        UserTask task = Add("Silinecek", TaskSize.Small, minute: 0);
        UserTask other = Add("Kalacak", TaskSize.Small, minute: 1);

        _repository.Delete(task.Id, At(2));

        Assert.Equal([other], _repository.GetAll());
        Assert.Equal(1, Count("deleted_at IS NOT NULL"));
    }

    [Fact]
    public void GetAll_OpenTasksFirst_ThenCompleted_NewestFirst()
    {
        UserTask firstDone = Add("Önce biten", TaskSize.Small, minute: 4);
        UserTask lastDone = Add("Sonra biten", TaskSize.Small, minute: 1);
        UserTask oldOpen = Add("Eski açık", TaskSize.Small, minute: 0);
        UserTask newOpen = Add("Yeni açık", TaskSize.Small, minute: 3);
        _repository.Update(firstDone.Complete(At(10)), At(10));
        _repository.Update(lastDone.Complete(At(20)), At(20));

        Assert.Equal(
            [newOpen.Id, oldOpen.Id, lastDone.Id, firstDone.Id],
            _repository.GetAll().Select(task => task.Id));
    }

    private UserTask Add(string title, TaskSize size, int minute)
    {
        UserTask task = UserTask.Create(title, size);
        _repository.Add(task, At(minute));

        return task;
    }

    private int Count(string condition)
    {
        using SqliteConnection connection = _database.OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = $"SELECT COUNT(*) FROM tasks WHERE {condition}";

        return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    private static DateTimeOffset At(int minutes) => Start.AddMinutes(minutes);
}
