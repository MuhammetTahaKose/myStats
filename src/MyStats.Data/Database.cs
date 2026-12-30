using System.Globalization;
using Microsoft.Data.Sqlite;

namespace MyStats.Data;

/// <summary>Uygulamanın SQLite dosyası. Dosyayı açar ve yapısını güncel tutar.</summary>
/// <remarks>
/// Son çalışan migration'ın numarası dosyanın içinde, SQLite'ın uygulamalara ayırdığı
/// user_version alanında durur. Yeni dosyada bu sayı 0'dır.
/// </remarks>
public class Database
{
    private readonly string _path;
    private readonly IReadOnlyList<Migration> _migrations;

    public Database(string path)
        : this(path, Migration.LoadAll())
    {
    }

    /// <summary>Migration'ları dışarıdan alır. Testler böylece bilerek hatalı bir migration verebilir.</summary>
    public Database(string path, IReadOnlyList<Migration> migrations)
    {
        _path = path;
        _migrations = migrations;
    }

    /// <summary>
    /// Dosya yoksa oluşturur, eksik migration'ları sırayla çalıştırır. Her açılışta çağrılabilir.
    /// </summary>
    /// <exception cref="DatabaseTooNewException">Dosya daha yeni bir sürüme ait.</exception>
    public void Prepare()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path))!);

        using SqliteConnection connection = OpenConnection();
        int databaseVersion = ReadVersion(connection);
        int knownVersion = _migrations.Count == 0 ? 0 : _migrations.Max(migration => migration.Number);

        // Buraya kadar yalnızca okuma yapıldı, dosya değişmedi.
        if (databaseVersion > knownVersion)
        {
            throw new DatabaseTooNewException(databaseVersion, knownVersion);
        }

        foreach (Migration migration in _migrations.Where(migration => migration.Number > databaseVersion))
        {
            Run(connection, migration);
        }
    }

    /// <summary>Açık bir bağlantı verir. Kapatmak çağıranın işidir (using).</summary>
    public SqliteConnection OpenConnection()
    {
        SqliteConnectionStringBuilder builder = new()
        {
            DataSource = _path,

            // Havuz (pool) kapatılan bağlantıyı yeniden kullanmak için açık tutar.
            // Tek kullanıcıda kazancı yok, üstelik dosyayı kilitli bırakır.
            Pooling = false,

            // SQLite foreign key denetimini bağlantı başına açar. Kapalıyken olmayan bir görev yazılabilirdi.
            ForeignKeys = true,
        };

        SqliteConnection connection = new(builder.ToString());

        try
        {
            connection.Open();
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    // Tablo değişikliği ve yeni numara aynı transaction içindedir: ya ikisi de yazılır ya hiçbiri.
    // Commit satırına ulaşılamazsa using, transaction'ı kapatırken her şeyi geri alır (rollback).
    private static void Run(SqliteConnection connection, Migration migration)
    {
        using SqliteTransaction transaction = connection.BeginTransaction();
        using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;

        command.CommandText = migration.Sql;
        command.ExecuteNonQuery();

        // PRAGMA parametre kabul etmez. Number bir int olduğu için metne SQL karışamaz.
        command.CommandText = $"PRAGMA user_version = {migration.Number}";
        command.ExecuteNonQuery();

        transaction.Commit();
    }

    private static int ReadVersion(SqliteConnection connection)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "PRAGMA user_version";

        return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }
}
