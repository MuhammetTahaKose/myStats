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
    // SQLite'ın hata numaraları: dosyanın içi zarar görmüş, dosya hiç SQLite dosyası değil.
    private const int SqliteCorrupt = 11;
    private const int SqliteNotADatabase = 26;

    private const string FindSessionTable =
        "SELECT name FROM sqlite_master WHERE type = 'table' AND name = 'focus_sessions'";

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

    /// <summary>
    /// Kayıtların yerine verilen yedeği koyar. Yedek önce ayrı bir kopyada denetlenir ve güncellenir,
    /// asıl dosya ancak en sonda, tek adımda değişir. Ondan önceki her hatada kayıtlar olduğu gibi kalır.
    /// </summary>
    /// <param name="localNow">Şimdiki kayıtların kopyasına verilecek ad için yerel saat.</param>
    /// <exception cref="InvalidBackupException">Dosya bozuk veya bir myStats yedeği değil.</exception>
    /// <exception cref="DatabaseTooNewException">Yedek daha yeni bir sürüme ait.</exception>
    public void Restore(string backupPath, DateTime localNow)
    {
        string fullPath = Path.GetFullPath(_path);

        // Aynı klasörde durur: başka bir diske taşımak kopyalamaktır, tek adımda bitmez.
        string candidatePath = fullPath + ".geri-yukleme";
        Database candidate = new(candidatePath, _migrations);

        try
        {
            CopyBackup(backupPath, candidatePath);
            candidate.CheckAndUpdate();

            // Her seferinde yeni ad: ikinci bir geri yükleme, ilk kopyanın yerine geçmesin.
            BackUp(Path.Combine(BackupFolder, $"geri-yukleme-oncesi-{localNow:yyyy-MM-dd-HHmmss}.db"));
            File.Move(candidatePath, fullPath, overwrite: true);
        }
        finally
        {
            File.Delete(candidatePath);
        }
    }

    /// <summary>Açık bir bağlantı verir. Kapatmak çağıranın işidir (using).</summary>
    public SqliteConnection OpenConnection() => OpenConnection(SqliteOpenMode.ReadWriteCreate);

    private SqliteConnection OpenConnection(SqliteOpenMode mode)
    {
        SqliteConnectionStringBuilder builder = new()
        {
            DataSource = _path,
            Mode = mode,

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
    private string GetUpdateBackupPath(int databaseVersion) =>
        Path.Combine(BackupFolder, $"guncelleme-oncesi-{databaseVersion}.db");

    private string BackupFolder => Path.Combine(Path.GetDirectoryName(Path.GetFullPath(_path))!, "yedekler");

    private static void CopyBackup(string backupPath, string targetPath)
    {
        File.Delete(targetPath);

        if (!File.Exists(backupPath))
        {
            throw new FileNotFoundException("Seçilen dosya bulunamadı.");
        }

        try
        {
            // ReadOnly: kullanıcının yedeğine hiçbir şey yazılmaz.
            using SqliteConnection source = new Database(backupPath, []).OpenConnection(SqliteOpenMode.ReadOnly);
            using SqliteConnection target = new Database(targetPath, []).OpenConnection();
            source.BackupDatabase(target);
        }
        catch (SqliteException error) when (error.SqliteErrorCode is SqliteNotADatabase or SqliteCorrupt)
        {
            throw new InvalidBackupException("Seçilen dosya bozuk veya bir veritabanı değil.", error);
        }
    }

    /// <summary>Kopyanın sağlam bir myStats veritabanı olduğunu denetler ve yapısını günceller.</summary>
    private void CheckAndUpdate()
    {
        using SqliteConnection connection = OpenConnection();

        try
        {
            if (ReadText(connection, "PRAGMA integrity_check") != "ok")
            {
                throw new InvalidBackupException("Seçilen dosya bozuk.");
            }

            int version = ReadVersion(connection);
            int knownVersion = _migrations.Max(migration => migration.Number);

            // Başka bir programın dosyasında numara 0 veya anlamsız olabilir, tablolarımız da bulunmaz.
            if (version <= 0 || ReadText(connection, FindSessionTable) == null)
            {
                throw new InvalidBackupException("Seçilen dosya bir myStats yedeği değil.");
            }

            if (version > knownVersion)
            {
                throw new DatabaseTooNewException(version, knownVersion);
            }

            foreach (Migration migration in _migrations.Where(migration => migration.Number > version))
            {
                Run(connection, migration);
            }

            // foreign_key_check sorunlu her satır için bir sonuç verir, sorun yoksa hiç vermez.
            if (ReadText(connection, "PRAGMA foreign_key_check") != null)
            {
                throw new InvalidBackupException("Seçilen dosyadaki kayıtlar birbirini tutmuyor.");
            }

            ReadEverything();
        }
        catch (Exception error) when (error is SqliteException or FormatException or InvalidCastException or ArgumentException)
        {
            throw new InvalidBackupException("Seçilen dosyadaki kayıtlar okunamıyor.", error);
        }
    }

    // Uygulamanın açılışta okuyacağı her şey burada okunur. Okunamayan kayıt, asıl dosya değiştikten sonra değil şimdi anlaşılır.
    private void ReadEverything()
    {
        FocusSessionRepository sessions = new(this);
        sessions.GetHistory();
        sessions.GetActive();
        new TaskRepository(this).GetAll();
        new XpRepository(this).GetSnapshot();
        new SettingsRepository(this).Get();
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

    private static string? ReadText(SqliteConnection connection, string sql)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;

        return command.ExecuteScalar()?.ToString();
    }

    private static int ReadVersion(SqliteConnection connection)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "PRAGMA user_version";

        return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }
}
