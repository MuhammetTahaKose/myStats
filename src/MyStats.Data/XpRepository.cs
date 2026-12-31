using System.Globalization;
using Microsoft.Data.Sqlite;

namespace MyStats.Data;

/// <summary>XP hareketlerini yazar ve toplar. xp_events tablosunun SQL'i yalnızca buradadır.</summary>
/// <remarks>
/// static metotlar açık bir transaction ister: XP, kendisini doğuran değişiklikle birlikte yazılır.
/// </remarks>
public class XpRepository(Database database)
{
    /// <summary>Bütün hareketlerin toplamı. Hiç hareket yoksa 0.</summary>
    public int GetTotal()
    {
        using SqliteConnection connection = database.OpenConnection();
        using SqliteCommand command = connection.CreateCommand();

        // Satır yokken SUM NULL verir, COALESCE onu 0 yapar.
        command.CommandText = "SELECT COALESCE(SUM(amount), 0) FROM xp_events WHERE deleted_at IS NULL";

        return ReadInt(command);
    }

    /// <summary>En az bir seansın XP verdiği yerel günler, eskiden yeniye. Seri bu listeden hesaplanır.</summary>
    public IReadOnlyList<DateOnly> GetWorkedDays()
    {
        // HAVING, gruplar toplandıktan sonra eler: XP'si tamamen geri alınan gün listeye girmez.
        const string sql =
            """
            SELECT day
            FROM xp_events
            WHERE source_type = $sourceType AND deleted_at IS NULL
            GROUP BY day
            HAVING SUM(amount) > 0
            ORDER BY day
            """;

        using SqliteConnection connection = database.OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddWithValue("$sourceType", XpSource.FocusSessionType);

        return ReadDays(command);
    }

    public XpSnapshot GetSnapshot() => new(GetTotal(), GetWorkedDays());

    /// <summary>
    /// Kaynağın o günkü net XP'sini verilen değere getirir. Yalnızca eksik kalan fark eklenir:
    /// aynı çağrı tekrarlanınca hiçbir şey yazılmaz (idempotency), 0 verilince ödül geri alınır.
    /// </summary>
    public static void SetNet(SqliteTransaction transaction, XpSource source, DateOnly day, int amount, DateTimeOffset now)
    {
        const string sql =
            """
            INSERT INTO xp_events (id, source_type, source_id, day, amount, created_at, updated_at)
            VALUES ($id, $sourceType, $sourceId, $day, $amount, $now, $now)
            """;

        int difference = amount - GetNet(transaction, source, day);

        if (difference == 0)
        {
            return;
        }

        using SqliteCommand command = CreateCommand(transaction, sql);
        AddSource(command, source);
        command.Parameters.AddWithValue("$id", Guid.NewGuid().ToString());
        command.Parameters.AddWithValue("$day", SqlText.FromDay(day));
        command.Parameters.AddWithValue("$amount", difference);
        command.Parameters.AddWithValue("$now", SqlText.FromMoment(now));
        command.ExecuteNonQuery();
    }

    /// <summary>Kaynağa daha önce XP yazıldıysa hangi güne yazıldığı, yoksa null.</summary>
    internal static DateOnly? FindDay(SqliteTransaction transaction, XpSource source)
    {
        const string sql =
            """
            SELECT day
            FROM xp_events
            WHERE source_type = $sourceType AND source_id = $sourceId AND deleted_at IS NULL
            LIMIT 1
            """;

        using SqliteCommand command = CreateCommand(transaction, sql);
        AddSource(command, source);

        return command.ExecuteScalar() is string day ? SqlText.ToDay(day) : null;
    }

    /// <summary>Kaynağın net XP'sinin sıfırdan farklı olduğu günler.</summary>
    internal static IReadOnlyList<DateOnly> GetDaysWithNet(SqliteTransaction transaction, XpSource source)
    {
        const string sql =
            """
            SELECT day
            FROM xp_events
            WHERE source_type = $sourceType AND source_id = $sourceId AND deleted_at IS NULL
            GROUP BY day
            HAVING SUM(amount) <> 0
            """;

        using SqliteCommand command = CreateCommand(transaction, sql);
        AddSource(command, source);

        return ReadDays(command);
    }

    /// <summary>Bir günün bütün seanslarının net XP'si. Seri ödülü bu toplama girmez.</summary>
    internal static int GetFocusXpOfDay(SqliteTransaction transaction, DateOnly day)
    {
        const string sql =
            """
            SELECT COALESCE(SUM(amount), 0)
            FROM xp_events
            WHERE source_type = $sourceType AND day = $day AND deleted_at IS NULL
            """;

        using SqliteCommand command = CreateCommand(transaction, sql);
        command.Parameters.AddWithValue("$sourceType", XpSource.FocusSessionType);
        command.Parameters.AddWithValue("$day", SqlText.FromDay(day));

        return ReadInt(command);
    }

    private static int GetNet(SqliteTransaction transaction, XpSource source, DateOnly day)
    {
        const string sql =
            """
            SELECT COALESCE(SUM(amount), 0)
            FROM xp_events
            WHERE source_type = $sourceType AND source_id = $sourceId AND day = $day AND deleted_at IS NULL
            """;

        using SqliteCommand command = CreateCommand(transaction, sql);
        AddSource(command, source);
        command.Parameters.AddWithValue("$day", SqlText.FromDay(day));

        return ReadInt(command);
    }

    private static SqliteCommand CreateCommand(SqliteTransaction transaction, string sql)
    {
        SqliteCommand command = transaction.Connection!.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;

        return command;
    }

    private static void AddSource(SqliteCommand command, XpSource source)
    {
        command.Parameters.AddWithValue("$sourceType", source.Type);
        command.Parameters.AddWithValue("$sourceId", source.Id);
    }

    private static List<DateOnly> ReadDays(SqliteCommand command)
    {
        using SqliteDataReader reader = command.ExecuteReader();
        List<DateOnly> days = [];

        while (reader.Read())
        {
            days.Add(SqlText.ToDay(reader.GetString(0)));
        }

        return days;
    }

    private static int ReadInt(SqliteCommand command) =>
        Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
}
