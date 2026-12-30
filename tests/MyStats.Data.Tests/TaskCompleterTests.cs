using System.Globalization;
using Microsoft.Data.Sqlite;
using MyStats.Domain;

namespace MyStats.Data.Tests;

/// <summary>Görevin tamamlanması ile XP'sinin birlikte ve yalnızca bir kez yazıldığını dener.</summary>
public class TaskCompleterTests : IDisposable
{
    private static readonly TimeZoneInfo Istanbul = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

    // İstanbul saatiyle 1 Ocak 2026, 17:00.
    private static readonly DateTimeOffset Start = new(2026, 1, 1, 14, 0, 0, TimeSpan.Zero);

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "myStats-test-" + Guid.NewGuid());
    private readonly Database _database;
    private readonly TaskRepository _tasks;
    private readonly XpRepository _xp;
    private readonly TaskCompleter _completer;

    public TaskCompleterTests()
    {
        _database = new Database(Path.Combine(_folder, "test.db"));
        _database.Prepare();
        _tasks = new TaskRepository(_database);
        _xp = new XpRepository(_database);
        _completer = new TaskCompleter(_database, Istanbul);
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Theory]
    [InlineData(TaskSize.Small, 10)]
    [InlineData(TaskSize.Medium, 25)]
    [InlineData(TaskSize.Large, 60)]
    public void Complete_SavesTaskAndXpOfItsSize(TaskSize size, int xp)
    {
        UserTask completed = _completer.Complete(AddTask(size), Start);

        Assert.Equal(Start, completed.CompletedAt);
        Assert.Equal(completed, Assert.Single(_tasks.GetAll()));
        Assert.Equal([$"2026-01-01 {xp}"], ReadEvents());
    }

    [Fact]
    public void CompletingTwice_WritesXpOnce()
    {
        UserTask task = AddTask(TaskSize.Medium);

        // İkinci çağrı bir kez tamamlanmış haliyle, üçüncüsü ekranda kalmış eski haliyle.
        UserTask completed = _completer.Complete(task, Start);
        _completer.Complete(completed, Start.AddHours(1));
        _completer.Complete(task, Start.AddHours(2));

        Assert.Equal(25, _xp.GetTotal());
    }

    [Fact]
    public void StaleTaskCompletedNextDay_StillGivesOneReward()
    {
        UserTask task = AddTask(TaskSize.Medium);

        _completer.Complete(task, Start);
        _completer.Complete(task, Start.AddDays(1));

        Assert.Equal(25, _xp.GetTotal());
    }

    [Fact]
    public void CompleteReopenComplete_OnDifferentDays_NetXpNeverExceedsOneReward()
    {
        UserTask task = AddTask(TaskSize.Large);

        for (int day = 0; day < 6; day += 2)
        {
            task = _completer.Complete(task, Start.AddDays(day));
            Assert.Equal(60, _xp.GetTotal());

            task = _completer.Reopen(task, Start.AddDays(day + 1));
            Assert.Equal(0, _xp.GetTotal());
            Assert.Equal(task, Assert.Single(_tasks.GetAll()));
        }

        // Geri alma, ödülün yazıldığı günden düşülür ve hiçbir satır silinmez.
        Assert.Equal(
            ["2026-01-01 60", "2026-01-01 -60", "2026-01-03 60", "2026-01-03 -60", "2026-01-05 60", "2026-01-05 -60"],
            ReadEvents());
    }

    [Fact]
    public void ReopenedTask_ResizedAndCompleted_GivesXpOfNewSize()
    {
        UserTask task = _completer.Complete(AddTask(TaskSize.Large), Start);
        task = _completer.Reopen(task, Start).Edit("Küçüldü", TaskSize.Small);
        _tasks.Update(task, Start);

        _completer.Complete(task, Start);

        Assert.Equal(10, _xp.GetTotal());
    }

    [Fact]
    public void Reopen_OpenTask_WritesNoXp()
    {
        _completer.Reopen(AddTask(TaskSize.Small), Start);

        Assert.Empty(ReadEvents());
    }

    [Fact]
    public void XpIsWrittenToLocalDay()
    {
        // UTC ile 1 Ocak 22:00, İstanbul'da 2 Ocak 01:00'dir.
        _completer.Complete(AddTask(TaskSize.Small), new DateTimeOffset(2026, 1, 1, 22, 0, 0, TimeSpan.Zero));

        Assert.Equal(["2026-01-02 10"], ReadEvents());
    }

    [Fact]
    public void TaskXp_DoesNotCountAsWorkedDay()
    {
        _completer.Complete(AddTask(TaskSize.Large), Start);

        Assert.Empty(_xp.GetWorkedDays());
    }

    [Fact]
    public void DeletingCompletedTask_KeepsXp()
    {
        UserTask completed = _completer.Complete(AddTask(TaskSize.Medium), Start);

        _tasks.Delete(completed.Id, Start);

        Assert.Equal(25, _xp.GetTotal());
    }

    [Fact]
    public void FailureHalfway_WritesNeitherCompletionNorXp()
    {
        UserTask task = AddTask(TaskSize.Medium);
        Execute(
            """
            CREATE TRIGGER fail_xp BEFORE INSERT ON xp_events
            BEGIN
                SELECT RAISE(ABORT, 'deneme hatası');
            END
            """);

        Assert.Throws<SqliteException>(() => _completer.Complete(task, Start));

        Assert.Equal(task, Assert.Single(_tasks.GetAll()));
        Assert.Equal(0, _xp.GetTotal());
    }

    private UserTask AddTask(TaskSize size)
    {
        UserTask task = UserTask.Create("Ödev", size);
        _tasks.Add(task, Start);

        return task;
    }

    private void Execute(string sql)
    {
        using SqliteConnection connection = _database.OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    // Her satır "gün miktar" biçiminde bir metne çevrilir, eklenme sırasıyla.
    private List<string> ReadEvents()
    {
        using SqliteConnection connection = _database.OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT day, amount FROM xp_events WHERE source_type = 'task' ORDER BY rowid";
        using SqliteDataReader reader = command.ExecuteReader();
        List<string> lines = [];

        while (reader.Read())
        {
            lines.Add($"{reader.GetString(0)} {reader.GetInt32(1).ToString(CultureInfo.InvariantCulture)}");
        }

        return lines;
    }
}
