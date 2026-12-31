using System.Globalization;
using Microsoft.Data.Sqlite;
using MyStats.Domain;

namespace MyStats.Data.Tests;

/// <summary>Seansın bitişi ile XP'sinin birlikte ve yalnızca bir kez yazıldığını dener.</summary>
public class SessionFinisherTests : IDisposable
{
    private static readonly TimeZoneInfo Istanbul = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

    // İstanbul saatiyle 1 Ocak 2026, 17:00.
    private static readonly DateTimeOffset Start = new(2026, 1, 1, 14, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly StartDay = new(2026, 1, 1);

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "myStats-test-" + Guid.NewGuid());
    private readonly Database _database;
    private readonly FocusSessionRepository _sessions;
    private readonly XpRepository _xp;
    private readonly SessionFinisher _finisher;

    public SessionFinisherTests()
    {
        _database = new Database(Path.Combine(_folder, "test.db"));
        _database.Prepare();
        _sessions = new FocusSessionRepository(_database);
        _xp = new XpRepository(_database);
        _finisher = new SessionFinisher(_database, Istanbul);
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void NoEvents_TotalIsZero()
    {
        Assert.Equal(0, _xp.GetTotal());
    }

    [Fact]
    public void FirstSessionOfDay_WritesEndFocusXpAndStreakXp()
    {
        FocusSession session = FinishSession(Start, minutes: 25);

        Assert.Equal(session.EndedAt, Assert.Single(_sessions.GetHistory()).Session.EndedAt);
        Assert.Equal(85, _xp.GetTotal());
        Assert.Equal(
            [$"focus_session {session.Id} 2026-01-01 75", "streak 2026-01-01 2026-01-01 10"],
            ReadEvents());
    }

    [Fact]
    public void SecondSessionOfDay_GetsNoStreakXp()
    {
        FinishSession(Start, minutes: 25);
        FinishSession(Start.AddHours(1), minutes: 20);

        Assert.Equal(75 + 10 + 60, _xp.GetTotal());
    }

    [Fact]
    public void SessionsOnDifferentDays_EachGetStreakXp()
    {
        FinishSession(Start, minutes: 25);
        FinishSession(Start.AddDays(1), minutes: 25);

        Assert.Equal(2 * 85, _xp.GetTotal());
    }

    [Fact]
    public void ShortSession_IsInHistoryWithoutAnyXp()
    {
        FinishSession(Start, minutes: 9);

        Assert.Single(_sessions.GetHistory());
        Assert.Empty(ReadEvents());

        // Kısa seans günün seri ödülünü harcamaz, sıradaki seans onu alır.
        FinishSession(Start.AddHours(1), minutes: 10);

        Assert.Equal(30 + 10, _xp.GetTotal());
    }

    [Fact]
    public void SessionPastMidnight_IsWrittenToStartDay()
    {
        // İstanbul'da 23:50'de başlar, ertesi gün 00:15'te biter.
        FinishSession(new DateTimeOffset(2026, 1, 1, 20, 50, 0, TimeSpan.Zero), minutes: 25);

        Assert.All(ReadEvents(), line => Assert.Contains("2026-01-01", line));
    }

    [Fact]
    public void FinishingTwice_WritesXpOnce()
    {
        FocusSession session = FinishSession(Start, minutes: 25);

        _finisher.Finish(session, Start.AddHours(1));

        Assert.Equal(2, ReadEvents().Count);
        Assert.Equal(85, _xp.GetTotal());
    }

    [Fact]
    public void FinishingTwiceInAnotherTimeZone_StaysOnFirstDay()
    {
        // Auckland'da bu an ertesi gündür. Gün yeniden hesaplansaydı seans ikinci kez XP alırdı.
        FocusSession session = FinishSession(Start, minutes: 25);
        TimeZoneInfo auckland = TimeZoneInfo.FindSystemTimeZoneById("Pacific/Auckland");
        Assert.NotEqual(StartDay, LocalDay.Of(session, auckland));

        new SessionFinisher(_database, auckland).Finish(session, Start.AddHours(1));

        Assert.Equal(85, _xp.GetTotal());
    }

    [Fact]
    public void CompleteUndoComplete_NetXpNeverExceedsOneReward()
    {
        FocusSession session = FinishSession(Start, minutes: 25);

        for (int i = 0; i < 3; i++)
        {
            SetNet(XpSource.ForSession(session.Id), 0);
            Assert.Equal(10, _xp.GetTotal());

            // Geri almak iki kez istenirse ikincisi bir şey yazmaz.
            SetNet(XpSource.ForSession(session.Id), 0);
            Assert.Equal(10, _xp.GetTotal());

            _finisher.Finish(session, Start.AddHours(1));
            Assert.Equal(85, _xp.GetTotal());
        }

        // Hiçbir satır silinmedi veya değiştirilmedi: 2 ilk ödül, sonra 3 kez geri al ve ver.
        Assert.Equal(2 + 3 * 2, ReadEvents().Count);
    }

    [Fact]
    public void FailureHalfway_WritesNeitherEndNorXp()
    {
        // Tetikleyici (trigger) son adımda, seri XP'si yazılırken bilerek hata verir.
        Execute(
            """
            CREATE TRIGGER fail_streak BEFORE INSERT ON xp_events
            WHEN NEW.source_type = 'streak'
            BEGIN
                SELECT RAISE(ABORT, 'deneme hatası');
            END
            """);
        FocusSession session = new(TimeSpan.FromMinutes(25), Start);
        _sessions.Add(session, Start);
        session.End(Start.AddMinutes(25));

        Assert.Throws<SqliteException>(() => _finisher.Finish(session, Start.AddMinutes(25)));

        Assert.Empty(ReadEvents());
        Assert.Empty(_sessions.GetHistory());
        Assert.Equal(session.Id, _sessions.GetActive()?.Id);

        // Engel kalkınca aynı düğmeye yeniden basılabilir.
        Execute("DROP TRIGGER fail_streak");
        _finisher.Finish(session, Start.AddMinutes(26));

        Assert.Equal(85, _xp.GetTotal());
    }

    [Fact]
    public void WorkedDays_AreDaysWithNetFocusXp()
    {
        FinishSession(Start.AddDays(2), minutes: 25);
        FinishSession(Start.AddDays(1), minutes: 9);
        FocusSession undone = FinishSession(Start, minutes: 25);
        FinishSession(Start.AddDays(2).AddHours(1), minutes: 10);

        Assert.Equal([StartDay, StartDay.AddDays(2)], _xp.GetWorkedDays());

        SetNet(XpSource.ForSession(undone.Id), 0);

        Assert.Equal([StartDay.AddDays(2)], _xp.GetWorkedDays());
    }

    [Fact]
    public void RunningSession_CannotBeFinished()
    {
        FocusSession session = new(TimeSpan.FromMinutes(25), Start);
        _sessions.Add(session, Start);

        Assert.Throws<ArgumentException>(() => _finisher.Finish(session, Start));
        Assert.Empty(ReadEvents());
    }

    [Fact]
    public void OldDatabase_IsUpgradedAndSessionsGetXpOnce()
    {
        // v0.2.0'ın dosyası: yalnızca ilk migration çalışmış, seanslar XP'siz kaydedilmiş.
        string path = Path.Combine(_folder, "old.db");
        Database old = new(path, Migration.LoadAll().Take(1).ToList());
        old.Prepare();
        Guid first = AddOldSession(old, Start, workedMinutes: 25);
        Guid tooShort = AddOldSession(old, Start.AddHours(1), workedMinutes: 5);
        Guid last = AddOldSession(old, Start.AddDays(1), workedMinutes: 10);
        Guid running = AddOldSession(old, Start.AddDays(2), workedMinutes: null);

        Database upgraded = new(path);
        XpRepository xp = new(upgraded);

        // İkinci tur, ikinci açılıştır: yeni satır eklememeli.
        for (int opening = 0; opening < 2; opening++)
        {
            upgraded.Prepare();
            new SessionFinisher(upgraded, Istanbul).AwardMissing(Start.AddDays(3));

            Assert.Equal(75 + 10 + 30 + 10, xp.GetTotal());
            Assert.Equal(4, ReadEvents(upgraded).Count);
            Assert.Equal(
                [last, tooShort, first],
                new FocusSessionRepository(upgraded).GetHistory().Select(entry => entry.Session.Id));
            Assert.Equal(running, new FocusSessionRepository(upgraded).GetActive()?.Id);
        }
    }

    [Fact]
    public void AwardMissing_DoesNotGiveBackUndoneXp()
    {
        FocusSession session = FinishSession(Start, minutes: 25);
        SetNet(XpSource.ForSession(session.Id), 0);

        _finisher.AwardMissing(Start.AddDays(1));

        Assert.Equal(10, _xp.GetTotal());
    }

    private FocusSession FinishSession(DateTimeOffset startedAt, int minutes)
    {
        FocusSession session = new(TimeSpan.FromMinutes(minutes), startedAt);
        _sessions.Add(session, startedAt);
        session.End(startedAt.AddMinutes(minutes));
        _finisher.Finish(session, startedAt.AddMinutes(minutes));

        return session;
    }

    // Bugünkü repository yeni sütunları da yazar, eski dosyada onlar yoktur. Bu yüzden satır o günkü SQL ile eklenir.
    private static Guid AddOldSession(Database database, DateTimeOffset startedAt, int? workedMinutes)
    {
        Guid id = Guid.NewGuid();
        using SqliteConnection connection = database.OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO focus_sessions
                (id, planned_ticks, started_at, total_paused_ticks, ended_at, created_at, updated_at)
            VALUES ($id, $plannedTicks, $startedAt, 0, $endedAt, $startedAt, $startedAt)
            """;
        command.Parameters.AddWithValue("$id", id.ToString());
        command.Parameters.AddWithValue("$plannedTicks", TimeSpan.FromMinutes(25).Ticks);
        command.Parameters.AddWithValue("$startedAt", startedAt.ToString("O", CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue(
            "$endedAt",
            workedMinutes is int minutes
                ? startedAt.AddMinutes(minutes).ToString("O", CultureInfo.InvariantCulture)
                : DBNull.Value);
        command.ExecuteNonQuery();

        return id;
    }

    private void SetNet(XpSource source, int amount)
    {
        using SqliteConnection connection = _database.OpenConnection();
        using SqliteTransaction transaction = connection.BeginTransaction();
        XpRepository.SetNet(transaction, source, StartDay, amount, Start.AddHours(1));
        transaction.Commit();
    }

    private void Execute(string sql)
    {
        using SqliteConnection connection = _database.OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private List<string> ReadEvents() => ReadEvents(_database);

    // Her satır "tür kimlik gün miktar" biçiminde bir metne çevrilir, eklenme sırasıyla.
    private static List<string> ReadEvents(Database database)
    {
        using SqliteConnection connection = database.OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT source_type, source_id, day, amount FROM xp_events ORDER BY rowid";
        using SqliteDataReader reader = command.ExecuteReader();
        List<string> lines = [];

        while (reader.Read())
        {
            string amount = reader.GetInt32(3).ToString(CultureInfo.InvariantCulture);
            lines.Add($"{reader.GetString(0)} {reader.GetString(1)} {reader.GetString(2)} {amount}");
        }

        return lines;
    }
}
