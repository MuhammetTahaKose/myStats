namespace MyStats.Domain;

/// <summary>Biten seanslardan çıkan istatistikler. Saklanmaz, her seferinde yeniden hesaplanır.</summary>
public class FocusStatistics
{
    /// <summary>Isı haritasındaki hafta sayısı, bu hafta dahil.</summary>
    public const int Weeks = 26;

    /// <summary>Genel ortalama ve saatler için bakılan gün sayısı, bugün dahil. Tam hafta olduğu için her gün eşit sayılır.</summary>
    public const int RecentDays = 28;

    // Seanslar başladıkları güne göre kümelenir. SQL'deki GROUP BY'ın C# karşılığıdır,
    // SQLite saat dilimlerini tanımadığı için burada yapılır.
    private readonly ILookup<DateOnly, FocusSession> _sessions;
    private readonly TimeZoneInfo _timeZone;

    /// <param name="sessions">GetFirstDay ile bugün arasında başlamış, biten seanslar.</param>
    /// <param name="timeZone">Bir anın hangi güne ve saate düştüğünü belirler.</param>
    public FocusStatistics(IReadOnlyCollection<FocusSession> sessions, DateOnly today, TimeZoneInfo timeZone)
    {
        _sessions = sessions.ToLookup(session => LocalDay.Of(session, timeZone));
        _timeZone = timeZone;
        Today = today;
        Days = _sessions.ToDictionary(day => day.Key, day => GetPeriod(day.Key, day.Key).Total);
        Recent = GetPeriod(today.AddDays(1 - RecentDays), today);
    }

    public DateOnly Today { get; }

    public DateOnly Monday => LocalDay.GetMonday(Today);

    /// <summary>Çalışılan günler ve toplam süreleri. Hiç çalışılmayan gün listede yoktur.</summary>
    public IReadOnlyDictionary<DateOnly, TimeSpan> Days { get; }

    /// <summary>Son 4 hafta.</summary>
    public PeriodStatistics Recent { get; }

    /// <summary>İstatistiklerin baktığı ilk gün: 26 haftanın ilk pazartesisi.</summary>
    public static DateOnly GetFirstDay(DateOnly today) => LocalDay.GetMonday(today).AddDays(-7 * (Weeks - 1));

    /// <summary>
    /// Günlük süreyi ısı haritasının kademesine çevirir (binning): 0 hiç çalışılmadı,
    /// 1 yarım saatten az, 2 bir saatten az, 3 iki saatten az, 4 iki saat ve üstü.
    /// </summary>
    public static int GetHeatLevel(TimeSpan worked) => worked.TotalMinutes switch
    {
        <= 0 => 0,
        < 30 => 1,
        < 60 => 2,
        < 120 => 3,
        _ => 4,
    };

    /// <summary>İki gün arasındaki seansların özeti, iki gün de dahil.</summary>
    public PeriodStatistics GetPeriod(DateOnly first, DateOnly last) => PeriodStatistics.Create(
        _sessions.Where(day => day.Key >= first && day.Key <= last).SelectMany(day => day).ToList(), _timeZone);

    public PeriodStatistics GetWeek(DateOnly monday) => GetPeriod(monday, monday.AddDays(6));

    public TimeSpan GetDay(DateOnly day) => Days.GetValueOrDefault(day);
}
