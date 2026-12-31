using System.Globalization;
using Microsoft.Data.Sqlite;
using MyStats.Domain;

namespace MyStats.Data.Tests;

/// <summary>
/// Entegrasyon testleri: sınıfı, SQL'i ve geçici klasördeki gerçek SQLite dosyasını birlikte dener.
/// </summary>
public class FocusSessionRepositoryTests : IDisposable
{
    // Saniyenin küsuratı bilerek var: yuvarlanan tek bir tick bile testleri bozar.
    private static readonly DateTimeOffset Start =
        new DateTimeOffset(2026, 1, 1, 14, 0, 0, TimeSpan.Zero).AddTicks(1234567);

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "myStats-test-" + Guid.NewGuid());
    private readonly Database _database;
    private readonly FocusSessionRepository _repository;

    public FocusSessionRepositoryTests()
    {
        _database = new Database(Path.Combine(_folder, "test.db"));
        _database.Prepare();
        _repository = new FocusSessionRepository(_database);
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void RunningSession_IsReadBackUnchanged()
    {
        FocusSession session = AddSession(Start);
        session.Pause(At(5).AddTicks(1));
        session.Resume(At(10).AddTicks(3));
        _repository.Update(session, At(10));

        FocusSession? active = _repository.GetActive();

        AssertSame(session, active);
        Assert.False(active!.IsPaused);
    }

    [Fact]
    public void PausedSession_IsReadBackUnchanged()
    {
        FocusSession session = AddSession(Start);
        session.Pause(At(10).AddTicks(7));
        _repository.Update(session, At(10));

        FocusSession? active = _repository.GetActive();

        AssertSame(session, active);
        Assert.True(active!.IsPaused);
    }

    [Fact]
    public void ExpiredSession_IsReadBackUnchanged()
    {
        FocusSession session = AddSession(Start);
        session.Pause(At(5).AddTicks(1));
        session.Resume(At(10).AddTicks(3));
        session.End(At(90));
        _repository.Update(session, At(90));

        // Çalışılan süre tam sınırdadır. Anlar yuvarlansaydı Restore bu seansı reddedebilirdi.
        FocusSession finished = Assert.Single(_repository.GetHistory()).Session;

        AssertSame(session, finished);
        Assert.Equal(session.Duration, finished.GetWorked(At(90)));
    }

    [Fact]
    public void LocalTime_IsStoredAsUtc()
    {
        // Türkiye saatiyle 17:00, UTC ile 14:00'tür.
        FocusSession session = AddSession(new DateTimeOffset(2026, 1, 1, 17, 0, 0, TimeSpan.FromHours(3)));

        Assert.Equal("2026-01-01T14:00:00.0000000+00:00", ReadValue(session, "started_at"));
        AssertSame(session, _repository.GetActive());
    }

    [Fact]
    public void SessionWithTask_KeepsItsTaskWhenActiveAndWhenFinished()
    {
        UserTask task = AddTask();
        FocusSession session = new(TimeSpan.FromMinutes(25), Start, task.Id);
        _repository.Add(session, Start);

        AssertSame(session, _repository.GetActive());

        session.End(At(12));
        _repository.Update(session, At(12));

        AssertSame(session, Assert.Single(_repository.GetHistory()).Session);
    }

    [Fact]
    public void SessionWithUnknownTask_IsRejected()
    {
        FocusSession session = new(TimeSpan.FromMinutes(25), Start, taskId: Guid.NewGuid());

        Assert.Throws<SqliteException>(() => _repository.Add(session, Start));
        Assert.Null(_repository.GetActive());
    }

    [Fact]
    public void DeletedTask_KeepsItsSessions()
    {
        UserTask task = AddTask();
        FocusSession session = new(TimeSpan.FromMinutes(25), Start, task.Id);
        _repository.Add(session, Start);
        session.End(At(12));
        _repository.Update(session, At(12));

        new TaskRepository(_database).Delete(task.Id, At(20));

        AssertSame(session, Assert.Single(_repository.GetHistory()).Session);
    }

    [Fact]
    public void GetActive_NoActiveSession_ReturnsNull()
    {
        Assert.Null(_repository.GetActive());

        AddEndedSession(Start, minutes: 10);

        Assert.Null(_repository.GetActive());
    }

    [Fact]
    public void GetActive_IgnoresEndedAndDeletedSessions()
    {
        AddEndedSession(At(-60), minutes: 10);
        FocusSession active = AddSession(Start);
        MarkDeleted(AddSession(At(5)));

        AssertSame(active, _repository.GetActive());
    }

    [Fact]
    public void GetHistory_ReturnsNewestFirst()
    {
        // Eklenme sırası bilerek karışık, sırayı SQL kurmalı.
        FocusSession middle = AddEndedSession(At(100), minutes: 10);
        FocusSession newest = AddEndedSession(At(200), minutes: 10);
        FocusSession oldest = AddEndedSession(Start, minutes: 10);

        Assert.Equal([newest.Id, middle.Id, oldest.Id], _repository.GetHistory().Select(entry => entry.Session.Id));
    }

    [Fact]
    public void GetHistory_IgnoresActiveAndDeletedSessions()
    {
        FocusSession finished = AddEndedSession(Start, minutes: 10);
        MarkDeleted(AddEndedSession(At(100), minutes: 10));
        AddSession(At(200));

        AssertSame(finished, Assert.Single(_repository.GetHistory()).Session);
    }

    [Fact]
    public void TooShortSession_IsKeptButMarkedDeleted()
    {
        FocusSession session = AddSession(Start);
        session.End(Start.AddSeconds(59));
        _repository.Update(session, At(1));

        Assert.Empty(_repository.GetHistory());
        Assert.Null(_repository.GetActive());
        Assert.NotNull(ReadValue(session, "deleted_at"));
    }

    [Fact]
    public void Update_ChangesOnlyGivenSessionAndKeepsCreatedAt()
    {
        FocusSession other = AddEndedSession(At(-60), minutes: 10);
        FocusSession session = AddSession(Start);
        string? createdAt = ReadValue(session, "created_at");

        session.End(At(12));
        _repository.Update(session, At(12));

        Assert.Equal(createdAt, ReadValue(session, "created_at"));
        Assert.NotEqual(createdAt, ReadValue(session, "updated_at"));
        AssertSame(other, _repository.GetHistory()[1].Session);
    }

    [Fact]
    public void Update_UnknownSession_Throws()
    {
        FocusSession neverAdded = new(TimeSpan.FromMinutes(25), Start);

        Assert.Throws<InvalidOperationException>(() => _repository.Update(neverAdded, Start));
    }

    [Fact]
    public void ReopenedApp_RunningSessionKeepsCounting()
    {
        FocusSession session = AddSession(Start);

        FocusSession? restored = ReopenRepository().GetActive();

        // Uygulama 10 dakika kapalı kaldı, süre bu arada da aktı.
        AssertSame(session, restored);
        Assert.Equal(TimeSpan.FromMinutes(15), restored!.GetRemaining(At(10)));
    }

    [Fact]
    public void ReopenedApp_PausedSessionStaysPausedAndCanResume()
    {
        FocusSession session = AddSession(Start);
        session.Pause(At(10));
        _repository.Update(session, At(10));

        FocusSessionRepository reopened = ReopenRepository();
        FocusSession restored = reopened.GetActive()!;

        Assert.True(restored.IsPaused);
        Assert.Equal(TimeSpan.FromMinutes(15), restored.GetRemaining(At(60)));

        restored.Resume(At(60));
        reopened.Update(restored, At(60));

        Assert.Equal(TimeSpan.FromMinutes(14), ReopenRepository().GetActive()!.GetRemaining(At(61)));
    }

    [Fact]
    public void ReopenedApp_SessionExpiredWhileClosed_EndsWhenTimeRanOut()
    {
        AddSession(Start);

        FocusSessionRepository reopened = ReopenRepository();
        FocusSession restored = reopened.GetActive()!;
        restored.End(At(300));
        reopened.Update(restored, At(300));

        Assert.Null(reopened.GetActive());
        Assert.Equal(At(25), Assert.Single(reopened.GetHistory()).Session.EndedAt);
    }

    [Fact]
    public void History_ReadsTaskTitles_AlsoOfDeletedTasks()
    {
        TaskRepository tasks = new(new Database(Path.Combine(_folder, "test.db")));
        UserTask kept = UserTask.Create("Ödev", TaskSize.Small);
        UserTask deleted = UserTask.Create("Silinen", TaskSize.Small);
        tasks.Add(kept, Start);
        tasks.Add(deleted, Start);

        AddFinished(Start, taskId: null);
        AddFinished(At(100), kept.Id);
        AddFinished(At(200), deleted.Id);
        tasks.Update(kept.Edit("Yeni ad", TaskSize.Small), At(300));
        tasks.Delete(deleted.Id, At(300));

        Assert.Equal(["Silinen", "Yeni ad", null], _repository.GetHistory().Select(entry => entry.TaskTitle));

        void AddFinished(DateTimeOffset start, Guid? taskId)
        {
            FocusSession session = new(TimeSpan.FromMinutes(25), start, taskId);
            _repository.Add(session, start);
            session.End(start.AddMinutes(25));
            _repository.Update(session, start.AddMinutes(25));
        }
    }

    // Uygulamayı kapatıp açmayı taklit eder: bellekteki nesneler yenidir, yalnızca dosya aynıdır.
    private FocusSessionRepository ReopenRepository()
    {
        Database database = new(Path.Combine(_folder, "test.db"));
        database.Prepare();

        return new FocusSessionRepository(database);
    }

    private static void AssertSame(FocusSession expected, FocusSession? actual)
    {
        Assert.NotNull(actual);
        Assert.Equal(expected.Id, actual.Id);
        Assert.Equal(expected.Duration, actual.Duration);
        Assert.Equal(expected.StartedAt, actual.StartedAt);
        Assert.Equal(expected.TaskId, actual.TaskId);
        Assert.Equal(expected.TotalPaused, actual.TotalPaused);
        Assert.Equal(expected.PausedAt, actual.PausedAt);
        Assert.Equal(expected.EndedAt, actual.EndedAt);
        Assert.Equal(expected.GetRemaining(At(20)), actual.GetRemaining(At(20)));
    }

    private UserTask AddTask()
    {
        UserTask task = UserTask.Create("Veri yapıları ödevi", TaskSize.Medium);
        new TaskRepository(_database).Add(task, Start);

        return task;
    }

    private FocusSession AddSession(DateTimeOffset startedAt)
    {
        FocusSession session = new(TimeSpan.FromMinutes(25), startedAt);
        _repository.Add(session, startedAt);

        return session;
    }

    private FocusSession AddEndedSession(DateTimeOffset startedAt, int minutes)
    {
        FocusSession session = AddSession(startedAt);
        DateTimeOffset end = startedAt.AddMinutes(minutes);
        session.End(end);
        _repository.Update(session, end);

        return session;
    }

    // Geçmişten silme ekranı henüz yok, bu yüzden test sütunu doğrudan doldurur.
    private void MarkDeleted(FocusSession session)
    {
        using SqliteConnection connection = _database.OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "UPDATE focus_sessions SET deleted_at = '2026-01-01' WHERE id = $id";
        command.Parameters.AddWithValue("$id", session.Id.ToString());
        Assert.Equal(1, command.ExecuteNonQuery());
    }

    // Sütun adı parametre olamaz. Buraya yalnızca testlerin içindeki sabit adlar gelir.
    private string? ReadValue(FocusSession session, string column)
    {
        using SqliteConnection connection = _database.OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = $"SELECT {column} FROM focus_sessions WHERE id = $id";
        command.Parameters.AddWithValue("$id", session.Id.ToString());
        object? value = command.ExecuteScalar();

        return value is DBNull ? null : Convert.ToString(value, CultureInfo.InvariantCulture);
    }

    private static DateTimeOffset At(int minutes) => Start.AddMinutes(minutes);
}
