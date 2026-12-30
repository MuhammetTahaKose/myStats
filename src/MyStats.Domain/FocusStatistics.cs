namespace MyStats.Domain;

/// <summary>Biten seanslardan çıkan istatistikler. Saklanmaz, her seferinde yeniden hesaplanır.</summary>
/// <param name="Days">Çalışılan günler ve toplam süreleri. Hiç çalışılmayan gün listede yoktur.</param>
/// <param name="AverageSession">Son 4 haftanın ortalama seansı. O sürede seans yoksa null.</param>
/// <param name="Hours">Son 4 haftada günün her saatine düşen çalışma. 24 değer, ilki 00:00-01:00.</param>
/// <param name="RecentSessions">Son 4 haftada biten seans sayısı.</param>
public record FocusStatistics(
    DateOnly Today,
    IReadOnlyDictionary<DateOnly, TimeSpan> Days,
    TimeSpan? AverageSession,
    IReadOnlyList<TimeSpan> Hours,
    int RecentSessions)
{
    /// <summary>Isı haritasındaki hafta sayısı, bu hafta dahil.</summary>
    public const int Weeks = 26;

    /// <summary>Ortalama ve saatler için bakılan gün sayısı, bugün dahil. Tam hafta olduğu için her gün eşit sayılır.</summary>
    public const int RecentDays = 28;

    public DateOnly Monday => LocalDay.GetMonday(Today);

    public TimeSpan ThisWeek => GetWeek(Monday);

    public TimeSpan LastWeek => GetWeek(Monday.AddDays(-7));

    /// <summary>En çok çalışılan saat (0-23). Eşitlikte erken olan, çalışma yoksa null.</summary>
    public int? BestHour
    {
        get
        {
            TimeSpan longest = Hours.Max();
            return longest == TimeSpan.Zero ? null : Hours.ToList().IndexOf(longest);
        }
    }

    /// <summary>İstatistiklerin baktığı ilk gün: 26 haftanın ilk pazartesisi.</summary>
    public static DateOnly GetFirstDay(DateOnly today) => LocalDay.GetMonday(today).AddDays(-7 * (Weeks - 1));

    /// <param name="sessions">GetFirstDay ile bugün arasında başlamış, biten seanslar.</param>
    /// <param name="timeZone">Bir anın hangi güne ve saate düştüğünü belirler.</param>
    public static FocusStatistics Create(IReadOnlyCollection<FocusSession> sessions, DateOnly today, TimeZoneInfo timeZone)
    {
        // SQL'deki GROUP BY'ın C# karşılığı. SQLite saat dilimlerini tanımadığı için gruplama burada yapılır.
        Dictionary<DateOnly, TimeSpan> days = sessions
            .GroupBy(session => LocalDay.Of(session, timeZone))
            .ToDictionary(group => group.Key, Sum);

        DateOnly firstRecentDay = today.AddDays(1 - RecentDays);
        List<FocusSession> recent = sessions
            .Where(session => LocalDay.Of(session, timeZone) >= firstRecentDay)
            .ToList();
        TimeSpan[] hours = new TimeSpan[24];

        foreach (FocusSession session in recent)
        {
            AddToHours(hours, session, timeZone);
        }

        TimeSpan? average = recent.Count == 0 ? null : Sum(recent) / recent.Count;

        return new FocusStatistics(today, days, average, hours, recent.Count);
    }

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

    public TimeSpan GetDay(DateOnly day) => Days.GetValueOrDefault(day);

    private TimeSpan GetWeek(DateOnly monday) =>
        TimeSpan.FromTicks(Enumerable.Range(0, 7).Sum(day => GetDay(monday.AddDays(day)).Ticks));

    private static TimeSpan Sum(IEnumerable<FocusSession> sessions) =>
        TimeSpan.FromTicks(sessions.Sum(session => GetWorked(session).Ticks));

    private static TimeSpan GetWorked(FocusSession session) => session.GetWorked(GetEnd(session));

    private static DateTimeOffset GetEnd(FocusSession session) => session.EndedAt
        ?? throw new ArgumentException("İstatistiğe yalnızca biten seans girer.");

    /// <summary>Seansı dokunduğu saatlere paylaştırır: 09:50-10:15 arası, 9'a 10 ve 10'a 15 dakika yazar.</summary>
    private static void AddToHours(TimeSpan[] hours, FocusSession session, TimeZoneInfo timeZone)
    {
        DateTimeOffset end = GetEnd(session);
        TimeSpan length = end - session.StartedAt;

        if (length <= TimeSpan.Zero)
        {
            return;
        }

        // Duraklamaların toplamı bilinir ama ne zaman oldukları bilinmez.
        // Bu yüzden çalışma, başlangıç ile bitiş arasına eşit dağılmış sayılır.
        double workedShare = GetWorked(session) / length;
        DateTimeOffset moment = session.StartedAt;

        while (moment < end)
        {
            // Saat her adımda yeniden çevrilir: seans sürerken yaz saatine geçilmiş olabilir.
            TimeSpan localTime = TimeZoneInfo.ConvertTime(moment, timeZone).TimeOfDay;
            DateTimeOffset nextHour = moment + (TimeSpan.FromHours(localTime.Hours + 1) - localTime);
            DateTimeOffset stop = nextHour < end ? nextHour : end;

            hours[localTime.Hours] += (stop - moment) * workedShare;
            moment = stop;
        }
    }
}
