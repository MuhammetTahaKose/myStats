using System.Globalization;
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
    private const string Columns = "id, planned_ticks, started_at, total_paused_ticks, paused_at, ended_at";

    /// <summary>Yeni seansı ekler.</summary>
    public void Add(FocusSession session, DateTimeOffset now)
    {
        const string sql =
            """
            INSERT INTO focus_sessions
                (id, planned_ticks, started_at, total_paused_ticks, paused_at, ended_at,
                 created_at, updated_at, deleted_at)
            VALUES
                ($id, $plannedTicks, $startedAt, $totalPausedTicks, $pausedAt, $endedAt,
                 $now, $now, $deletedAt)
            """;

        using SqliteConnection connection = database.OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddWithValue("$plannedTicks", session.Duration.Ticks);
        command.Parameters.AddWithValue("$startedAt", ToText(session.StartedAt));
        AddChangingValues(command, session, now);
        command.ExecuteNonQuery();
    }

    /// <summary>Kayıtlı seansın son durumunu yazar. Süre ve başlangıç hiç değişmediği için yazılmaz.</summary>
    /// <exception cref="InvalidOperationException">Seans daha önce eklenmemiş.</exception>
    public void Update(FocusSession session, DateTimeOffset now)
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

        using SqliteConnection connection = database.OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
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

    /// <summary>Biten seansları en yeniden eskiye getirir. Silinmiş olanlar gelmez.</summary>
    public IReadOnlyList<FocusSession> GetFinished()
    {
        const string sql =
            $"""
            SELECT {Columns}
            FROM focus_sessions
            WHERE ended_at IS NOT NULL AND deleted_at IS NULL
            ORDER BY ended_at DESC
            """;

        return ReadSessions(sql);
    }

    // Add ve Update'in ortak parametreleri.
    private static void AddChangingValues(SqliteCommand command, FocusSession session, DateTimeOffset now)
    {
        // Kuralı FocusSession bilir, burada yalnızca sonucu yazılır: geçmişe girmeyen seans silinmiş sayılır.
        bool isTooShort = session.EndedAt != null && !session.BelongsInHistory;

        command.Parameters.AddWithValue("$id", session.Id.ToString());
        command.Parameters.AddWithValue("$totalPausedTicks", session.TotalPaused.Ticks);
        command.Parameters.AddWithValue("$pausedAt", ToTextOrNull(session.PausedAt));
        command.Parameters.AddWithValue("$endedAt", ToTextOrNull(session.EndedAt));
        command.Parameters.AddWithValue("$now", ToText(now));
        command.Parameters.AddWithValue("$deletedAt", ToTextOrNull(isTooShort ? now : null));
    }

    private List<FocusSession> ReadSessions(string sql)
    {
        using SqliteConnection connection = database.OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;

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
        startedAt: ToMoment(reader.GetString(2)),
        totalPaused: TimeSpan.FromTicks(reader.GetInt64(3)),
        pausedAt: reader.IsDBNull(4) ? null : ToMoment(reader.GetString(4)),
        endedAt: reader.IsDBNull(5) ? null : ToMoment(reader.GetString(5)));

    // "O" biçimi bir tick bile yuvarlamaz: 2026-01-01T14:00:00.0000000+00:00
    // Hepsi UTC ve aynı uzunlukta olduğu için metin sırası zaman sırasıyla aynıdır, ORDER BY doğru çalışır.
    private static string ToText(DateTimeOffset moment) =>
        moment.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture);

    // SQL'deki NULL'ın C# karşılığı null değil, DBNull.Value'dur.
    private static object ToTextOrNull(DateTimeOffset? moment) =>
        moment == null ? DBNull.Value : ToText(moment.Value);

    private static DateTimeOffset ToMoment(string text) =>
        DateTimeOffset.ParseExact(text, "O", CultureInfo.InvariantCulture);
}
