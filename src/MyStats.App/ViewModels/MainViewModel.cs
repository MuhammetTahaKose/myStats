using System.Collections.ObjectModel;
using MyStats.Data;

namespace MyStats.App;

/// <summary>Pencerenin view model'i: ekranların view model'lerini kurar ve birbirine bağlar.</summary>
public class MainViewModel
{
    /// <param name="database">Hazırlanmış (Prepare) veritabanı.</param>
    public MainViewModel(Database database, TimeProvider clock, Action<string> showError)
    {
        FocusSessionRepository sessions = new(database);
        PlayerProgress progress = new(new XpRepository(database));
        SaveGuard guard = new(showError);

        Timer = new TimerViewModel(
            sessions, new SessionFinisher(database, clock.LocalTimeZone), progress, guard, clock);
        History = new ObservableCollection<HistoryItem>(
            sessions.GetFinished().Select(session => new HistoryItem(session)));

        Timer.SessionFinished += session => History.Insert(0, new HistoryItem(session));
    }

    public TimerViewModel Timer { get; }

    /// <summary>Biten seanslar, en yeni başta. Eleman eklenince ekrana haber verir, satır kendiliğinden belirir.</summary>
    public ObservableCollection<HistoryItem> History { get; }
}
