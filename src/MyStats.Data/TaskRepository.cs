using System.Globalization;
using Microsoft.Data.Sqlite;
using MyStats.Domain;

namespace MyStats.Data;

/// <summary>Görevleri veritabanına yazar ve oradan okur. tasks tablosunun SQL'i buradadır.</summary>
public class TaskRepository(Database database)
{
    /// <summary>Yeni görevi ekler.</summary>
    public void Add(UserTask task, DateTimeOffset now)
    {
        const string sql =
            """
            INSERT INTO tasks (id, title, size, completed_at, created_at, updated_at)
            VALUES ($id, $title, $size, $completedAt, $now, $now)
            """;

        using SqliteConnection connection = database.OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        AddValues(command, task, now);
        command.ExecuteNonQuery();
    }

    /// <summary>Kayıtlı görevin son halini yazar.</summary>
    /// <exception cref="InvalidOperationException">Görev daha önce eklenmemiş veya silinmiş.</exception>
    public void Update(UserTask task, DateTimeOffset now)
    {
        using SqliteConnection connection = database.OpenConnection();
        using SqliteTransaction transaction = connection.BeginTransaction();
        Update(transaction, task, now);
        transaction.Commit();
    }

    /// <summary>Update'in başka bir yazmayla aynı transaction içinde çalışan hali.</summary>
    internal static void Update(SqliteTransaction transaction, UserTask task, DateTimeOffset now)
    {
        const string sql =
            """
            UPDATE tasks
            SET title = $title,
                size = $size,
                completed_at = $completedAt,
                updated_at = $now
            WHERE id = $id AND deleted_at IS NULL
            """;

        using SqliteCommand command = transaction.Connection!.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        AddValues(command, task, now);

        if (command.ExecuteNonQuery() == 0)
        {
            throw new InvalidOperationException($"Güncellenecek görev veritabanında yok: {task.Id}");
        }
    }

    /// <summary>
    /// Görevi silinmiş olarak işaretler. Satır yerinde kalır, bağlı seanslar adını okumaya devam eder.
    /// </summary>
    public void Delete(Guid taskId, DateTimeOffset now)
    {
        const string sql =
            "UPDATE tasks SET deleted_at = $now, updated_at = $now WHERE id = $id AND deleted_at IS NULL";

        using SqliteConnection connection = database.OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddWithValue("$id", taskId.ToString());
        command.Parameters.AddWithValue("$now", SqlText.FromMoment(now));
        command.ExecuteNonQuery();
    }

    /// <summary>
    /// Silinmemiş görevler: önce açık olanlar (en yeni eklenen başta), sonra tamamlananlar (en son biten başta).
    /// </summary>
    public IReadOnlyList<UserTask> GetAll()
    {
        // "completed_at IS NOT NULL" açık görevde 0, tamamlananda 1 verir, 0 öne gelir.
        const string sql =
            """
            SELECT id, title, size, completed_at
            FROM tasks
            WHERE deleted_at IS NULL
            ORDER BY completed_at IS NOT NULL, COALESCE(completed_at, created_at) DESC
            """;

        using SqliteConnection connection = database.OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;

        using SqliteDataReader reader = command.ExecuteReader();
        List<UserTask> tasks = [];

        while (reader.Read())
        {
            tasks.Add(UserTask.Restore(
                id: Guid.Parse(reader.GetString(0)),
                title: reader.GetString(1),
                size: ToSize(reader.GetString(2)),
                completedAt: reader.IsDBNull(3) ? null : SqlText.ToMoment(reader.GetString(3))));
        }

        return tasks;
    }

    /// <summary>Verilen aralıkta tamamlanan görevlerin sayısı. from dahil, to hariçtir. Sonradan silinenler de sayılır.</summary>
    public int CountCompletedBetween(DateTimeOffset from, DateTimeOffset to)
    {
        const string sql = "SELECT COUNT(*) FROM tasks WHERE completed_at >= $from AND completed_at < $to";

        using SqliteConnection connection = database.OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddWithValue("$from", SqlText.FromMoment(from));
        command.Parameters.AddWithValue("$to", SqlText.FromMoment(to));

        return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    private static void AddValues(SqliteCommand command, UserTask task, DateTimeOffset now)
    {
        command.Parameters.AddWithValue("$id", task.Id.ToString());
        command.Parameters.AddWithValue("$title", task.Title);
        command.Parameters.AddWithValue("$size", FromSize(task.Size));
        command.Parameters.AddWithValue("$completedAt", SqlText.FromMomentOrNull(task.CompletedAt));
        command.Parameters.AddWithValue("$now", SqlText.FromMoment(now));
    }

    // Enum'un sıra numarası yerine adı saklanır: koddaki sıra değişse de eski kayıtların anlamı değişmez.
    private static string FromSize(TaskSize size) => size switch
    {
        TaskSize.Small => "small",
        TaskSize.Medium => "medium",
        TaskSize.Large => "large",
        _ => throw new ArgumentOutOfRangeException(nameof(size)),
    };

    private static TaskSize ToSize(string text) => text switch
    {
        "small" => TaskSize.Small,
        "medium" => TaskSize.Medium,
        "large" => TaskSize.Large,
        _ => throw new FormatException($"Bilinmeyen görev büyüklüğü: {text}"),
    };
}
