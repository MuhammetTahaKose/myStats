using System.Globalization;
using Microsoft.Data.Sqlite;

namespace MyStats.Data.Tests;

/// <summary>Her testte asıl dosyada "new", yedekte "old" kimlikli birer seans vardır.</summary>
public sealed class RestoreTests : IDisposable
{
    private static readonly DateTime Now = new(2026, 1, 2, 3, 4, 5);

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "myStats-test-" + Guid.NewGuid());
    private readonly string _path;
    private readonly string _backupPath;
    private readonly Database _database;

    public RestoreTests()
    {
        _path = Path.Combine(_folder, "data", "test.db");
        _backupPath = Path.Combine(_folder, "yedek.db");
        _database = Create(_path, "new", Migration.LoadAll().Count);
    }

    [Fact]
    public void Restore_ReplacesRecordsAndKeepsCopyOfOldOnes()
    {
        Create(_backupPath, "old", Migration.LoadAll().Count);
        byte[] backup = File.ReadAllBytes(_backupPath);

        _database.Restore(_backupPath, Now);

        Assert.Equal("old", ReadIds(_database));
        Assert.Equal("new", ReadIds(new Database(SafetyPath)));
        Assert.Equal(backup, File.ReadAllBytes(_backupPath));
        Assert.Equal([_path], Directory.GetFiles(Path.GetDirectoryName(_path)!));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void Restore_OldVersion_IsUpdated(int version)
    {
        Create(_backupPath, "old", version);

        _database.Restore(_backupPath, Now);

        Assert.Equal("old", ReadIds(_database));
        Assert.Equal(Migration.LoadAll().Count.ToString(CultureInfo.InvariantCulture), Read(_database, "PRAGMA user_version"));
        Assert.Equal("0", Read(_database, "SELECT COUNT(*) FROM settings"));
    }

    [Fact]
    public void Restore_NewerVersion_IsRejected()
    {
        Execute(Create(_backupPath, "old", 5), "PRAGMA user_version = 99");

        Assert.Throws<DatabaseTooNewException>(Restore);
        AssertUnchanged();
    }

    [Theory]
    [InlineData("CREATE TABLE notes (id TEXT)")]
    [InlineData("CREATE TABLE notes (id TEXT); PRAGMA user_version = 3")]
    [InlineData("CREATE TABLE focus_sessions (id TEXT); PRAGMA user_version = 5")]
    public void Restore_FileOfAnotherProgram_IsRejected(string sql)
    {
        Execute(new Database(_backupPath), sql);

        Assert.Throws<InvalidBackupException>(Restore);
        AssertUnchanged();
    }

    [Fact]
    public void Restore_UnreadableRecord_IsRejected()
    {
        Execute(Create(_backupPath, "old", 5), "UPDATE focus_sessions SET started_at = 'dün'");

        Assert.Throws<InvalidBackupException>(Restore);
        AssertUnchanged();
    }

    [Fact]
    public void Restore_DamagedFile_IsRejected()
    {
        Create(_backupPath, "old", 5);

        // İlk sayfa (başlık) sağlam kalır, geri kalanı bozulur.
        byte[] bytes = File.ReadAllBytes(_backupPath);
        Array.Fill<byte>(bytes, 0xAB, 4096, bytes.Length - 4096);
        File.WriteAllBytes(_backupPath, bytes);

        Assert.Throws<InvalidBackupException>(Restore);
        AssertUnchanged();
    }

    [Fact]
    public void Restore_MissingFile_IsNotCreated()
    {
        Assert.Throws<FileNotFoundException>(Restore);

        Assert.False(File.Exists(_backupPath));
        AssertUnchanged();
    }

    [Fact]
    public void Restore_WhenUpdateFails_KeepsRecords()
    {
        Create(_backupPath, "old", 4);
        Migration broken = new(5, "DELETE FROM focus_sessions; INSERT INTO missing_table VALUES (1)");
        Database database = new(_path, [.. Migration.LoadAll().Take(4), broken]);

        Assert.Throws<InvalidBackupException>(() => database.Restore(_backupPath, Now));
        AssertUnchanged();
    }

    [Fact]
    public void Restore_WhenSafetyCopyFails_KeepsRecords()
    {
        Create(_backupPath, "old", 5);
        File.WriteAllText(Path.GetDirectoryName(SafetyPath)!, "");

        Assert.ThrowsAny<IOException>(Restore);
        Assert.Equal("new", ReadIds(_database));
    }

    [Fact]
    public void Restore_WhenLastStepFails_KeepsRecords()
    {
        Create(_backupPath, "old", 5);

        // Dosyayı açık tutan başka bir program, yerine yenisinin konmasını engeller.
        using (new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        {
            Assert.ThrowsAny<Exception>(Restore);
        }

        Assert.Equal("new", ReadIds(_database));
        Assert.Equal([_path], Directory.GetFiles(Path.GetDirectoryName(_path)!));
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string SafetyPath =>
        Path.Combine(Path.GetDirectoryName(_path)!, "yedekler", "geri-yukleme-oncesi-2026-01-02-030405.db");

    private void Restore() => _database.Restore(_backupPath, Now);

    private void AssertUnchanged()
    {
        Assert.Equal("new", ReadIds(_database));
        Assert.Equal([_path], Directory.GetFileSystemEntries(Path.GetDirectoryName(_path)!));
    }

    private static Database Create(string path, string sessionId, int version)
    {
        new Database(path, Migration.LoadAll().Take(version).ToList()).Prepare();
        Database database = new(path);
        Execute(
            database,
            $"""
            INSERT INTO focus_sessions
                (id, planned_ticks, started_at, paused_at, total_paused_ticks, ended_at, created_at, updated_at)
            VALUES
                ('{ToGuid(sessionId)}', 15000000000, '2026-01-01T10:00:00.0000000+00:00', NULL, 0,
                 '2026-01-01T10:25:00.0000000+00:00', '2026-01-01', '2026-01-01')
            """);

        return database;
    }

    private static string ToGuid(string id) =>
        id == "old" ? "11111111-1111-1111-1111-111111111111" : "22222222-2222-2222-2222-222222222222";

    private static string? ReadIds(Database database) =>
        Read(database, "SELECT group_concat(id) FROM focus_sessions")?.Replace(ToGuid("old"), "old").Replace(ToGuid("new"), "new");

    private static void Execute(Database database, string sql) => Read(database, sql);

    private static string? Read(Database database, string sql)
    {
        using SqliteConnection connection = database.OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;

        return command.ExecuteScalar()?.ToString();
    }
}
