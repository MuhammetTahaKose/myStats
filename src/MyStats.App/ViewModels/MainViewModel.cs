using System.Collections.ObjectModel;
using MyStats.Data;

namespace MyStats.App;

/// <summary>Pencerenin view model'i: ekranların view model'lerini kurar ve birbirine bağlar.</summary>
public class MainViewModel
{
    /// <param name="database">Hazırlanmış (Prepare) veritabanı.</param>
    public MainViewModel(Database database, TimeProvider clock, IDialogs dialogs)
    {
        FocusSessionRepository sessions = new(database);
        PlayerProgress progress = new(new XpRepository(database));
        SaveGuard guard = new(dialogs);

        Timer = new TimerViewModel(
            sessions, new SessionFinisher(database, clock.LocalTimeZone), progress, guard, clock);
        Tasks = new TasksViewModel(
            new TaskRepository(database), new TaskCompleter(database, clock.LocalTimeZone),
            progress, guard, dialogs, clock);
        History = new ObservableCollection<HistoryItem>(
            sessions.GetFinished().Select(session => new HistoryItem(session)));

        Timer.SessionFinished += session => History.Insert(0, new HistoryItem(session));
    }

    public TimerViewModel Timer { get; }

    public TasksViewModel Tasks { get; }

    /// <summary>Biten seanslar, en yeni başta. Eleman eklenince ekrana haber verir, satır kendiliğinden belirir.</summary>
    public ObservableCollection<HistoryItem> History { get; }
}
