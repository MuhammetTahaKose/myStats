using Microsoft.Data.Sqlite;
using MyStats.Domain;

namespace MyStats.Data;

/// <summary>
/// Odak seanslarını veritabanına yazar ve oradan okur. focus_sessions tablosunun SQL'i yalnızca buradadır.
/// </summary>
/// <remarks>
/// SQL metinleri sabittir (const). Değerler metne eklenmez, $ ile başlayan parametrelerle ayrı gönderilir.
/// </remarks>
public class FocusSessionRepository(Database database)
{
    // Okurken sütunlara sıra numarasıyla erişilir. Sıra, ReadSession metodundakiyle aynı olmalı.
    // Geçmişte tasks tablosu da okunduğu ve onun da id sütunu olduğu için id'nin tablosu yazılır.
    private const string Columns =
        "focus_sessions.id, planned_ticks, started_at, total_paused_ticks, paused_at, ended_at, task_id";

    /// <summary>Yeni seansı ekler.</summary>
    public void Add(FocusSession session, DateTimeOffset now)
    {
        const string sql =
            """
            INSERT INTO focus_sessions
                (id, planned_ticks, started_at, total_paused_ticks, paused_at, ended_at, task_id,
                 created_at, updated_at, deleted_at)
            VALUES
                ($id, $plannedTicks, $startedAt, $totalPausedTicks, $pausedAt, $endedAt, $taskId,
                 $now, $now, $deletedAt)
            """;

        using SqliteConnection connection = database.OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddWithValue("$plannedTicks", session.Duration.Ticks);
        command.Parameters.AddWithValue("$startedAt", SqlText.FromMoment(session.StartedAt));
        command.Parameters.AddWithValue("$taskId", (object?)session.TaskId?.ToString() ?? DBNull.Value);
        AddChangingValues(command, session, now);
        command.ExecuteNonQuery();
    }

    /// <summary>Kayıtlı seansın son durumunu yazar. Süre, başlangıç ve görev hiç değişmediği için yazılmaz.</summary>
    /// <exception cref="InvalidOperationException">Seans daha önce eklenmemiş.</exception>
    public void Update(FocusSession session, DateTimeOffset now)
    {
        using SqliteConnection connection = database.OpenConnection();
        using SqliteTransaction transaction = connection.BeginTransaction();
        Update(transaction, session, now);
        transaction.Commit();
    }

    /// <summary>Update'in başka bir yazmayla aynı transaction içinde çalışan hali.</summary>
    internal static void Update(SqliteTransaction transaction, FocusSession session, DateTimeOffset now)
    {
        const string sql =
            """
            UPDATE focus_sessions
            SET total_paused_ticks = $totalPausedTicks,
                paused_at = $pausedAt,
                ended_at = $endedAt,
                updated_at = $now,
                deleted_at = $deletedAt
            WHERE id = $id
            """;

        using SqliteCommand command = transaction.Connection!.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        AddChangingValues(command, session, now);

        // ExecuteNonQuery, değişen satır sayısını verir. Satır yoksa SQL hata vermez, burada denetlenir.
        if (command.ExecuteNonQuery() == 0)
        {
            throw new InvalidOperationException($"Güncellenecek seans veritabanında yok: {session.Id}");
        }
    }

    /// <summary>Süren (çalışan veya duraklatılmış) seansı getirir, yoksa null döner.</summary>
    public FocusSession? GetActive()
    {
        const string sql =
            $"""
            SELECT {Columns}
            FROM focus_sessions
            WHERE ended_at IS NULL AND deleted_at IS NULL
            ORDER BY started_at DESC
            LIMIT 1
            """;

        return ReadSessions(sql).SingleOrDefault();
    }

    /// <summary>Biten seansları görevlerinin adıyla, en yeniden eskiye getirir. Silinmiş seanslar gelmez.</summary>
    public IReadOnlyList<HistoryEntry> GetHistory()
    {
        // LEFT JOIN, görevi olmayan seansı da getirir, title o satırda NULL olur. JOIN yazılsaydı seans kaybolurdu.
        // Silinen görev elenmez: seansın ne için yapıldığı geçmişte görünmeye devam eder.
        const string sql =
            $"""
            SELECT {Columns}, tasks.title
            FROM focus_sessions
            LEFT JOIN tasks ON tasks.id = focus_sessions.task_id
            WHERE ended_at IS NOT NULL AND focus_sessions.deleted_at IS NULL
            ORDER BY ended_at DESC
            """;

        using SqliteConnection connection = database.OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;

        using SqliteDataReader reader = command.ExecuteReader();
        List<HistoryEntry> entries = [];

        while (reader.Read())
        {
            entries.Add(new HistoryEntry(ReadSession(reader), reader.IsDBNull(7) ? null : reader.GetString(7)));
        }

        return entries;
    }

    /// <summary>Verilen aralıkta başlamış biten seanslar. from dahil, to hariçtir. Silinmiş olanlar gelmez.</summary>
    public IReadOnlyList<FocusSession> GetFinishedStartedBetween(DateTimeOffset from, DateTimeOffset to)
    {
        const string sql =
            $"""
            SELECT {Columns}
            FROM focus_sessions
            WHERE ended_at IS NOT NULL AND deleted_at IS NULL
              AND started_at >= $from AND started_at < $to
            """;

        using SqliteConnection connection = database.OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddWithValue("$from", SqlText.FromMoment(from));
        command.Parameters.AddWithValue("$to", SqlText.FromMoment(to));

        return ReadSessions(command);
    }

    /// <summary>Hiç XP satırı olmayan biten seanslar. Silinmiş olanlar gelmez.</summary>
    internal static IReadOnlyList<FocusSession> GetFinishedWithoutXp(SqliteTransaction transaction)
    {
        const string sql =
            $"""
            SELECT {Columns}
            FROM focus_sessions
            WHERE ended_at IS NOT NULL AND deleted_at IS NULL
              AND NOT EXISTS (
                  SELECT 1
                  FROM xp_events
                  WHERE source_type = $sourceType AND source_id = focus_sessions.id)
            ORDER BY ended_at
            """;

        using SqliteCommand command = transaction.Connection!.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        command.Parameters.AddWithValue("$sourceType", XpSource.FocusSessionType);

        return ReadSessions(command);
    }

    // Add ve Update'in ortak parametreleri.
    private static void AddChangingValues(SqliteCommand command, FocusSession session, DateTimeOffset now)
    {
        // Kuralı FocusSession bilir, burada yalnızca sonucu yazılır: geçmişe girmeyen seans silinmiş sayılır.
        bool isTooShort = session.EndedAt != null && !session.BelongsInHistory;

        command.Parameters.AddWithValue("$id", session.Id.ToString());
        command.Parameters.AddWithValue("$totalPausedTicks", session.TotalPaused.Ticks);
        command.Parameters.AddWithValue("$pausedAt", SqlText.FromMomentOrNull(session.PausedAt));
        command.Parameters.AddWithValue("$endedAt", SqlText.FromMomentOrNull(session.EndedAt));
        command.Parameters.AddWithValue("$now", SqlText.FromMoment(now));
        command.Parameters.AddWithValue("$deletedAt", SqlText.FromMomentOrNull(isTooShort ? now : null));
    }

    private List<FocusSession> ReadSessions(string sql)
    {
        using SqliteConnection connection = database.OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;

        return ReadSessions(command);
    }

    private static List<FocusSession> ReadSessions(SqliteCommand command)
    {
        using SqliteDataReader reader = command.ExecuteReader();
        List<FocusSession> sessions = [];

        // Read her çağrıda bir sonraki satıra geçer, satır kalmayınca false döner.
        while (reader.Read())
        {
            sessions.Add(ReadSession(reader));
        }

        return sessions;
    }

    private static FocusSession ReadSession(SqliteDataReader reader) => FocusSession.Restore(
        id: Guid.Parse(reader.GetString(0)),
        duration: TimeSpan.FromTicks(reader.GetInt64(1)),
        startedAt: SqlText.ToMoment(reader.GetString(2)),
        totalPaused: TimeSpan.FromTicks(reader.GetInt64(3)),
        pausedAt: reader.IsDBNull(4) ? null : SqlText.ToMoment(reader.GetString(4)),
        endedAt: reader.IsDBNull(5) ? null : SqlText.ToMoment(reader.GetString(5)),
        taskId: reader.IsDBNull(6) ? null : Guid.Parse(reader.GetString(6)));
}
