using System.Globalization;
using System.IO;
using Microsoft.Data.Sqlite;
using MyStats.Data;
using MyStats.Domain;

namespace MyStats.App.Tests;

/// <summary>Elle ilerletilen saat. Böylece 25 dakikalık seans testte beklenmeden biter.</summary>
public sealed class FakeClock(DateTimeOffset start) : TimeProvider
{
    private DateTimeOffset _now = start;

    public override TimeZoneInfo LocalTimeZone { get; } = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(double minutes) => _now = _now.AddMinutes(minutes);
}

/// <summary>Pencere açmaz: mesajları saklar, sorulara önceden verilen yanıtı döner.</summary>
public sealed class FakeDialogs : IDialogs
{
    public List<string> Errors { get; } = [];

    public List<string> Questions { get; } = [];

    public bool Answer { get; set; } = true;

    /// <summary>Dosya penceresinde seçilecek yol. null: vazgeçildi.</summary>
    public string? ChosenPath { get; set; }

    /// <summary>Dosya penceresi açıkken olacak iş.</summary>
    public Action? WhileChoosing { get; set; }

    public string? SuggestedName { get; private set; }

    public void ShowError(string message) => Errors.Add(message);

    public bool Confirm(string question)
    {
        Questions.Add(question);
        return Answer;
    }

    public string? ChooseBackupTarget(string suggestedName)
    {
        SuggestedName = suggestedName;
        return ChooseBackup();
    }

    public string? ChooseBackup()
    {
        WhileChoosing?.Invoke();
        return ChosenPath;
    }
}

/// <summary>Bilgisayarın başlangıç listesine dokunmaz.</summary>
public sealed class FakeAutoStart : IAutoStart
{
    public bool IsEnabled { get; private set; }

    public bool IsBlocked { get; set; }

    public void Set(bool isEnabled)
    {
        if (IsBlocked)
        {
            throw new UnauthorizedAccessException("deneme");
        }

        IsEnabled = isEnabled;
    }
}

/// <summary>Penceresiz uygulama: gerçek view model, geçici klasörde gerçek veritabanı ve sahte saat.</summary>
public sealed class TestApp : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "myStats-test-" + Guid.NewGuid());

    // İstanbul saatiyle 1 Ocak 2026, 17:00.
    public TestApp()
    {
        Database = new Database(Path.Combine(_folder, "test.db"));
        Database.Prepare();
        Main = Open();
    }

    /// <summary>Geçici klasördeki bir dosyanın yolu.</summary>
    public string PathOf(string name) => Path.Combine(_folder, name);

    public FakeClock Clock { get; } = new(new DateTimeOffset(2026, 1, 1, 14, 0, 0, TimeSpan.Zero));

    public Database Database { get; }

    public MainViewModel Main { get; private set; }

    public TimerViewModel Timer => Main.Timer;

    public TasksViewModel Tasks => Main.Tasks;

    /// <summary>Geçmiş ekranı açılınca görünecek satırlar.</summary>
    public IReadOnlyList<HistoryItem> History
    {
        get
        {
            Main.ReloadHistory();
            return Main.History;
        }
    }

    public FakeDialogs Dialogs { get; } = new();

    public FakeAutoStart AutoStart { get; } = new();

    /// <summary>Uygulamayı kapatıp açmayı taklit eder: view model yenidir, veritabanı aynıdır.</summary>
    public void Restart()
    {
        Main = Open();
        Timer.Tick();
    }

    /// <summary>Verilen süre kadar çalışıp seansı bitirir.</summary>
    public void WorkAndEnd(double minutes)
    {
        Timer.StartCommand.Execute(null);
        Clock.Advance(minutes);
        Timer.EndCommand.Execute(null);
    }

    /// <summary>Görevler ekranından görev ekler.</summary>
    public TaskItem AddTask(string title, TaskSize size)
    {
        // Aynı anda eklenen iki görevin sırası belirsiz olurdu.
        Clock.Advance(minutes: 1);
        Tasks.TitleText = title;
        Tasks.Size = size;
        Tasks.SaveCommand.Execute(null);

        return Tasks.Items[0];
    }

    public void Execute(string sql)
    {
        using SqliteConnection connection = Database.OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    public int ReadNumber(string sql)
    {
        using SqliteConnection connection = Database.OpenConnection();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;

        return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    /// <summary>Bu andan sonra XP yazmayı engeller, seans bitişi de onunla birlikte geri alınır.</summary>
    public void BreakXpWriting() => Execute(
        """
        CREATE TRIGGER fail_xp BEFORE INSERT ON xp_events
        BEGIN
            SELECT RAISE(ABORT, 'deneme hatası');
        END
        """);

    public void RepairXpWriting() => Execute("DROP TRIGGER fail_xp");

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private MainViewModel Open() => new(Database, Clock, Dialogs, AutoStart);
}
