using MyStats.Domain;

namespace MyStats.Data.Tests;

public class DayTotalsReaderTests : IDisposable
{
    private static readonly TimeZoneInfo Istanbul = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
    private static readonly DateOnly Day = new(2026, 1, 1);

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "myStats-test-" + Guid.NewGuid());
    private readonly FocusSessionRepository _sessions;
    private readonly TaskRepository _tasks;
    private readonly TaskCompleter _completer;
    private readonly DayTotalsReader _reader;

    public DayTotalsReaderTests()
    {
        Database database = new(Path.Combine(_folder, "test.db"));
        database.Prepare();
        _sessions = new FocusSessionRepository(database);
        _tasks = new TaskRepository(database);
        _completer = new TaskCompleter(database, Istanbul);
        _reader = new DayTotalsReader(_sessions, _tasks, Istanbul);
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void EmptyDay_IsZero()
    {
        Assert.Equal(new DayTotals(TimeSpan.Zero, 0), _reader.Get(Day));
    }

    [Fact]
    public void Focus_SumsWorkedTimeOfSessionsStartedThatLocalDay()
    {
        // İstanbul'da gün 00:00'da, yani UTC 21:00'de başlar.
        AddSession(Local(Day, 0, 0).AddSeconds(-1), minutes: 25);
        AddSession(Local(Day, 0, 0), minutes: 10);
        AddSession(Local(Day, 12, 0), minutes: 5, pausedMinutes: 30);

        // Gece yarısını geçen seans başladığı güne yazılır.
        AddSession(Local(Day, 23, 50), minutes: 25);
        AddSession(Local(Day.AddDays(1), 0, 0), minutes: 25);

        Assert.Equal(TimeSpan.FromMinutes(40), _reader.Get(Day).Focus);
    }

    [Fact]
    public void Focus_IgnoresRunningAndTooShortSessions()
    {
        AddSession(Local(Day, 12, 0), minutes: 0.5);
        _sessions.Add(new FocusSession(TimeSpan.FromMinutes(25), Local(Day, 13, 0)), Local(Day, 13, 0));

        Assert.Equal(TimeSpan.Zero, _reader.Get(Day).Focus);
    }

    [Fact]
    public void CompletedTasks_FollowCompletionAndUndo()
    {
        UserTask task = AddTask();
        AddTask();
        UserTask completed = _completer.Complete(task, Local(Day, 23, 59));

        Assert.Equal(1, _reader.Get(Day).CompletedTasks);
        Assert.Equal(0, _reader.Get(Day.AddDays(1)).CompletedTasks);

        _completer.Reopen(completed, Local(Day, 23, 59));
        Assert.Equal(0, _reader.Get(Day).CompletedTasks);
    }

    [Fact]
    public void CompletedTask_StillCountsAfterDeletion()
    {
        UserTask task = AddTask();
        _completer.Complete(task, Local(Day, 12, 0));
        _tasks.Delete(task.Id, Local(Day, 13, 0));

        Assert.Equal(1, _reader.Get(Day).CompletedTasks);
    }

    private static DateTimeOffset Local(DateOnly day, int hour, int minute) =>
        new(day.ToDateTime(new TimeOnly(hour, minute)), TimeSpan.FromHours(3));

    private void AddSession(DateTimeOffset start, double minutes, double pausedMinutes = 0)
    {
        FocusSession session = new(TimeSpan.FromMinutes(25), start);
        _sessions.Add(session, start);
        session.Pause(start);
        session.Resume(start.AddMinutes(pausedMinutes));

        DateTimeOffset end = start.AddMinutes(pausedMinutes + minutes);
        session.End(end);
        _sessions.Update(session, end);
    }

    private UserTask AddTask()
    {
        UserTask task = UserTask.Create("Görev", TaskSize.Small);
        _tasks.Add(task, Local(Day, 9, 0));

        return task;
    }
}
