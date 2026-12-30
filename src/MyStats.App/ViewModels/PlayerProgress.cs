using MyStats.Data;
using MyStats.Domain;

namespace MyStats.App;

/// <summary>
/// Kayıtlardan okunmuş son XP ve bugünün toplamları. Seans da görev de bunları değiştirir, ikisi de ardından burayı yeniler.
/// Seviyeyi ve bugünü gösteren ekran yalnızca burayı dinler.
/// </summary>
public class PlayerProgress : ObservableObject
{
    private readonly XpRepository _xpRepository;
    private readonly DayTotalsReader _dayTotals;
    private readonly TimeProvider _clock;

    public PlayerProgress(XpRepository xpRepository, DayTotalsReader dayTotals, TimeProvider clock)
    {
        _xpRepository = xpRepository;
        _dayTotals = dayTotals;
        _clock = clock;
        Day = GetToday();
        Today = dayTotals.Get(Day);
        Xp = xpRepository.GetSnapshot();
    }

    public XpSnapshot Xp { get; private set => Set(ref field, value); }

    public DayTotals Today { get; private set => Set(ref field, value); }

    /// <summary>Today'in ait olduğu yerel gün.</summary>
    public DateOnly Day { get; private set; }

    public void Reload()
    {
        // İkisi de okunduktan sonra yazılır: okuma hata verirse ekranda yarısı yeni, yarısı eski bilgi kalmaz.
        DateOnly day = GetToday();
        DayTotals today = _dayTotals.Get(day);
        XpSnapshot xp = _xpRepository.GetSnapshot();

        Day = day;
        Today = today;
        Xp = xp;
    }

    /// <summary>Uygulama gece yarısından sonra açık kaldıysa günü yeniler.</summary>
    public void CheckDay()
    {
        if (GetToday() != Day)
        {
            Reload();
        }
    }

    private DateOnly GetToday() => LocalDay.Of(_clock.GetUtcNow(), _clock.LocalTimeZone);
}
