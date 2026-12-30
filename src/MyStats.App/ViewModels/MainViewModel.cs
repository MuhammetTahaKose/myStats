using System.Collections.ObjectModel;
using MyStats.Data;

namespace MyStats.App;

/// <summary>Pencerenin view model'i: ekranların view model'lerini kurar ve birbirine bağlar.</summary>
public class MainViewModel
{
    private readonly FocusSessionRepository _sessions;

    /// <param name="database">Hazırlanmış (Prepare) veritabanı.</param>
    public MainViewModel(Database database, TimeProvider clock, IDialogs dialogs, IAutoStart autoStart)
    {
        _sessions = new FocusSessionRepository(database);
        TaskRepository tasks = new(database);
        PlayerProgress progress = new(
            new XpRepository(database), new DayTotalsReader(_sessions, tasks, clock.LocalTimeZone), clock);
        TaskCompleter completer = new(database, clock.LocalTimeZone);
        SaveGuard guard = new(dialogs);
        SettingsStore = new SettingsStore(new SettingsRepository(database), clock);

        Timer = new TimerViewModel(
            _sessions, new SessionFinisher(database, clock.LocalTimeZone), tasks, completer, progress, SettingsStore, guard, clock);
        Statistics = new StatisticsViewModel(new StatisticsReader(_sessions, clock.LocalTimeZone), clock);
        Tasks = new TasksViewModel(tasks, completer, progress, guard, dialogs, clock);

        Settings = new SettingsViewModel(SettingsStore, guard, dialogs, autoStart);
        Backup = new BackupViewModel(database, Timer, dialogs, clock);

        // Görevler ekranında yapılan değişiklik, sayaçtaki seçiciye ve özete de yansır.
        Tasks.Changed += Timer.ReloadTasks;
        ReloadHistory();
    }

    public TimerViewModel Timer { get; }

    public TasksViewModel Tasks { get; }

    public StatisticsViewModel Statistics { get; }

    public SettingsViewModel Settings { get; }

    public SettingsStore SettingsStore { get; }

    public BackupViewModel Backup { get; }

    /// <summary>Biten seanslar, en yeni başta.</summary>
    public ObservableCollection<HistoryItem> History { get; } = [];

    /// <summary>Geçmişi kayıtlardan yeniden okur. Ekran her açıldığında çağrılır, görevin yeni adı da böylece gelir.</summary>
    public void ReloadHistory()
    {
        History.Clear();

        foreach (HistoryEntry entry in _sessions.GetHistory())
        {
            History.Add(new HistoryItem(entry));
        }
    }
}
