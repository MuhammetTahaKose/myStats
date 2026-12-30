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
    /// Var olan dosyayı güncellemeden önce yedeğini alır.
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

        List<Migration> missing = _migrations.Where(migration => migration.Number > databaseVersion).ToList();

        // Numara 0 ise dosya yenidir, içinde korunacak bir şey yoktur.
        // Yedek yazılamazsa hata çıkar ve güncelleme hiç başlamaz.
        if (missing.Count > 0 && databaseVersion > 0)
        {
            BackUp(GetUpdateBackupPath(databaseVersion));
        }

        foreach (Migration migration in missing)
        {
            Run(connection, migration);
        }
    }

    /// <summary>
    /// Veritabanının tam bir kopyasını verilen dosyaya yazar. Aynı adda dosya varsa yerine geçer,
    /// kopyalama yarıda kalırsa eski dosya olduğu gibi durur.
    /// </summary>
    public void BackUp(string backupPath)
    {
        string fullPath = Path.GetFullPath(backupPath);
        string unfinishedPath = fullPath + ".tmp";
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        File.Delete(unfinishedPath);

        // Dosya kopyalamak yerine SQLite'ın kendi yolu (Online Backup API) kullanılır:
        // o sırada bir yazma sürse bile kopya yarım kalmış veri içermez.
        using (SqliteConnection source = OpenConnection())
        using (SqliteConnection target = new Database(unfinishedPath, []).OpenConnection())
        {
            source.BackupDatabase(target);
        }

        // Ad değiştirmek tek adımdır. Yarım kalan kopya hiçbir zaman gerçek yedeğin adını taşımaz.
        File.Move(unfinishedPath, fullPath, overwrite: true);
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

    // Yedek, güncellenmeden önceki yapının numarasını taşır: yedekler\guncelleme-oncesi-3.db
    private string GetUpdateBackupPath(int databaseVersion) => Path.Combine(
        Path.GetDirectoryName(Path.GetFullPath(_path))!,
        "yedekler",
        $"guncelleme-oncesi-{databaseVersion}.db");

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
