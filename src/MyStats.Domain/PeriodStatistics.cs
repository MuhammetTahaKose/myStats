namespace MyStats.Domain;

/// <summary>
/// Bir tarih aralığında biten seansların özeti. Aralık bir gün, bir hafta veya dört hafta olabilir, hesap aynıdır.
/// </summary>
/// <param name="Total">Aralıkta çalışılan süre.</param>
/// <param name="Sessions">Biten seans sayısı.</param>
/// <param name="Hours">Günün her saatine düşen çalışma. 24 değer, ilki 00:00-01:00.</param>
public record PeriodStatistics(TimeSpan Total, int Sessions, IReadOnlyList<TimeSpan> Hours)
{
    /// <summary>Ortalama seans. Aralıkta seans yoksa null.</summary>
    public TimeSpan? Average => Sessions == 0 ? null : Total / Sessions;

    /// <summary>En çok çalışılan saat (0-23). Eşitlikte erken olan, çalışma yoksa null.</summary>
    public int? BestHour
    {
        get
        {
            TimeSpan longest = Hours.Max();
            return longest == TimeSpan.Zero ? null : Hours.ToList().IndexOf(longest);
        }
    }

    /// <param name="sessions">Aralıkta başlamış, biten seanslar.</param>
    /// <param name="timeZone">Çalışmanın hangi saate düştüğünü belirler.</param>
    public static PeriodStatistics Create(IReadOnlyCollection<FocusSession> sessions, TimeZoneInfo timeZone)
    {
        TimeSpan[] hours = new TimeSpan[24];

        foreach (FocusSession session in sessions)
        {
            AddToHours(hours, session, timeZone);
        }

        return new PeriodStatistics(
            TimeSpan.FromTicks(sessions.Sum(session => GetWorked(session).Ticks)), sessions.Count, hours);
    }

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
