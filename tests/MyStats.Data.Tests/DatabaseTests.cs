using System.Globalization;
using Microsoft.Data.Sqlite;

namespace MyStats.Data.Tests;

/// <summary>
/// Bu testler sahte bir nesneyle değil, geçici klasördeki gerçek SQLite dosyasıyla çalışır.
/// xUnit her test için sınıfı yeniden oluşturur, bu yüzden her testin kendi klasörü olur.
/// </summary>
public class DatabaseTests : IDisposable
{
    private const string ValidSession =
        """
        INSERT INTO focus_sessions
            (id, planned_ticks, started_at, paused_at, total_paused_ticks, ended_at, created_at, updated_at)
        VALUES
            ('a', 15000000000, '2026-01-01', NULL, 0, NULL, '2026-01-01', '2026-01-01')
        """;

    // Uygulamadaki son migration'dan bir sonraki numara. Yeni migration eklenince testler bozulmaz.
    private static readonly int LatestVersion = Migration.LoadAll().Count;
    private static readonly int NextVersion = LatestVersion + 1;

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "myStats-test-" + Guid.NewGuid());
    private readonly string _path;

    public DatabaseTests()
    {
        // Klasör bilerek oluşturulmaz, onu da Database kurmalı.
        _path = Path.Combine(_folder, "test.db");
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Fact]
    public void Prepare_FirstRun_CreatesFileAndTable()
    {
        Database database = new(_path);

        database.Prepare();

        Assert.True(File.Exists(_path));
        Assert.True(TableExists(database, "focus_sessions"));
        Assert.True(TableExists(database, "xp_events"));
        Assert.True(TableExists(database, "tasks"));
        Assert.Equal(LatestVersion, ReadNumber(database, "PRAGMA user_version"));
    }

    [Fact]
    public void Prepare_SecondRun_KeepsRowsAndDoesNotRepeatMigration()
    {
        new Database(_path).Prepare();
        Execute(new Database(_path), ValidSession);

        // Migration tekrarlansaydı "table focus_sessions already exists" hatası çıkardı.
        Database reopened = new(_path);
        reopened.Prepare();

        Assert.Equal(1, ReadNumber(reopened, "SELECT COUNT(*) FROM focus_sessions"));
    }

    [Fact]
    public void Prepare_OlderDatabase_RunsOnlyMissingMigrationAndKeepsRows()
    {
        new Database(_path).Prepare();
        Execute(new Database(_path), ValidSession);

        Migration next = new(NextVersion, "ALTER TABLE focus_sessions ADD COLUMN note TEXT;");
        Database updated = new(_path, [.. Migration.LoadAll(), next]);
        updated.Prepare();

        Assert.Equal(NextVersion, ReadNumber(updated, "PRAGMA user_version"));
        Assert.Equal(1, ReadNumber(updated, "SELECT COUNT(*) FROM focus_sessions WHERE note IS NULL"));
    }

    [Fact]
    public void Prepare_Version2Database_KeepsSessionsAndXpWithoutTask()
    {
        // v0.3.0'ın dosyası: yalnızca ilk iki migration çalışmış.
        Database old = new(_path, Migration.LoadAll().Take(2).ToList());
        old.Prepare();
        Execute(old, ValidSession);
        Execute(
            old,
            """
            INSERT INTO xp_events (id, source_type, source_id, day, amount, created_at, updated_at)
            VALUES ('x', 'focus_session', 'a', '2026-01-01', 75, '2026-01-01', '2026-01-01')
            """);

        Database updated = new(_path);
        updated.Prepare();

        Assert.Equal(1, ReadNumber(updated, "SELECT COUNT(*) FROM focus_sessions WHERE id = 'a' AND task_id IS NULL"));
        Assert.Equal(75, ReadNumber(updated, "SELECT SUM(amount) FROM xp_events"));
    }

    [Fact]
    public void Prepare_OlderDatabase_BacksUpBeforeUpdating()
    {
        Database old = new(_path, Migration.LoadAll().Take(3).ToList());
        old.Prepare();
        Execute(old, ValidSession);

        new Database(_path).Prepare();

        // Yedek, güncellenmemiş yapıyı taşır: eski sürüm onu açabilir.
        Database backup = new(UpdateBackupPath(3), Migration.LoadAll().Take(3).ToList());
        backup.Prepare();
        Assert.Equal(3, ReadNumber(backup, "PRAGMA user_version"));
        Assert.Equal(1, ReadNumber(backup, "SELECT COUNT(*) FROM focus_sessions"));
    }

    [Fact]
    public void Prepare_NewOrCurrentDatabase_MakesNoBackup()
    {
        new Database(_path).Prepare();
        new Database(_path).Prepare();

        Assert.Equal([_path], Directory.GetFileSystemEntries(_folder));
    }

    [Fact]
    public void Prepare_WhenBackupFails_DoesNotUpdate()
    {
        Database old = new(_path, Migration.LoadAll().Take(3).ToList());
        old.Prepare();
        Execute(old, ValidSession);

        // Yedek klasörünün adında bir dosya varsa klasör oluşturulamaz.
        File.WriteAllText(Path.Combine(_folder, "yedekler"), "");

        Assert.ThrowsAny<IOException>(new Database(_path).Prepare);
        Assert.Equal(3, ReadNumber(old, "PRAGMA user_version"));
        Assert.Equal(1, ReadNumber(old, "SELECT COUNT(*) FROM focus_sessions"));
    }

    [Fact]
    public void BackUp_ReplacesOlderBackup()
    {
        string backupPath = Path.Combine(_folder, "yedek.db");
        Database database = new(_path);
        database.Prepare();
        database.BackUp(backupPath);
        Execute(database, ValidSession);

        database.BackUp(backupPath);

        Assert.Equal(1, ReadNumber(new Database(backupPath), "SELECT COUNT(*) FROM focus_sessions"));
        Assert.Equal(2, Directory.GetFiles(_folder).Length);
    }

    [Fact]
    public void SessionsByStart_AreReadWithIndex()
    {
        Database database = new(_path);
        database.Prepare();

        // EXPLAIN QUERY PLAN sorguyu çalıştırmaz, SQLite'ın satırlara nasıl ulaşacağını anlatır.
        using SqliteConnection connection = database.OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            "EXPLAIN QUERY PLAN SELECT * FROM focus_sessions WHERE started_at >= '2026' AND started_at < '2027'";
        using SqliteDataReader reader = command.ExecuteReader();
        reader.Read();

        Assert.Contains("USING INDEX ix_focus_sessions_started_at", reader.GetString(3));
    }

    [Fact]
    public void Prepare_FailingMigration_LeavesNoTrace()
    {
        new Database(_path).Prepare();
        Execute(new Database(_path), ValidSession);

        // İlk iki satır doğru, üçüncüsü hatalı: ilk ikisinin de geri alınması gerekir.
        Migration broken = new(NextVersion,
            """
            CREATE TABLE half_done (id TEXT);
            DELETE FROM focus_sessions;
            INSERT INTO missing_table VALUES (1);
            """);
        Database database = new(_path, [.. Migration.LoadAll(), broken]);

        Assert.Throws<SqliteException>(database.Prepare);

        Assert.False(TableExists(database, "half_done"));
        Assert.Equal(1, ReadNumber(database, "SELECT COUNT(*) FROM focus_sessions"));
        Assert.Equal(LatestVersion, ReadNumber(database, "PRAGMA user_version"));

        // Güncellemeden önce alınan yedek de sağlamdır.
        Assert.Equal(1, ReadNumber(new Database(UpdateBackupPath(LatestVersion)), "SELECT COUNT(*) FROM focus_sessions"));
    }

    [Fact]
    public void Prepare_NewerDatabase_ThrowsAndDoesNotTouchFile()
    {
        Database database = new(_path);
        database.Prepare();
        Execute(database, "PRAGMA user_version = 99");
        byte[] before = File.ReadAllBytes(_path);

        DatabaseTooNewException error = Assert.Throws<DatabaseTooNewException>(database.Prepare);

        Assert.Contains("99", error.Message);
        Assert.Equal(before, File.ReadAllBytes(_path));
    }

    [Fact]
    public void XpEvents_ZeroAmount_IsRejected()
    {
        Database database = new(_path);
        database.Prepare();

        Assert.Throws<SqliteException>(() => Execute(
            database,
            """
            INSERT INTO xp_events (id, source_type, source_id, day, amount, created_at, updated_at)
            VALUES ('a', 'streak', '2026-01-01', '2026-01-01', 0, '2026-01-01', '2026-01-01')
            """));
    }

    [Theory]
    [InlineData("planned_ticks = 0")]
    [InlineData("total_paused_ticks = -1")]
    [InlineData("paused_at = '2026-01-01', ended_at = '2026-01-01'")]
    [InlineData("id = NULL")]
    public void FocusSessions_InvalidValue_IsRejected(string change)
    {
        Database database = new(_path);
        database.Prepare();
        Execute(database, ValidSession);

        Assert.Throws<SqliteException>(() => Execute(database, $"UPDATE focus_sessions SET {change}"));
    }

    [Fact]
    public void LoadAll_NumbersStartAtOneWithoutGaps()
    {
        IEnumerable<int> numbers = Migration.LoadAll().Select(migration => migration.Number);

        Assert.NotEmpty(numbers);
        Assert.Equal(Enumerable.Range(1, numbers.Count()), numbers);
    }

    private string UpdateBackupPath(int version) =>
        Path.Combine(_folder, "yedekler", $"guncelleme-oncesi-{version}.db");

    private static bool TableExists(Database database, string name) =>
        ReadNumber(database, $"SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = '{name}'") == 1;

    private static void Execute(Database database, string sql)
    {
        using SqliteConnection connection = database.OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private static int ReadNumber(Database database, string sql)
    {
        using SqliteConnection connection = database.OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;

        return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }
}
