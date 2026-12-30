namespace MyStats.Domain.Tests;

public class FocusStatisticsTests
{
    private static readonly TimeZoneInfo Istanbul = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

    // Perşembe. Haftası 5 Ocak pazartesi başlar.
    private static readonly DateOnly Today = new(2026, 1, 8);

    [Fact]
    public void NoSessions_GivesEmptyStatistics()
    {
        FocusStatistics statistics = FocusStatistics.Create([], Today, Istanbul);

        Assert.Equal(TimeSpan.Zero, statistics.ThisWeek);
        Assert.Null(statistics.AverageSession);
        Assert.Null(statistics.BestHour);
        Assert.Equal(24, statistics.Hours.Count);
    }

    [Fact]
    public void Weeks_StartOnMonday()
    {
        FocusStatistics statistics = Create(
            Session(new DateTime(2026, 1, 4, 12, 0, 0), minutes: 10),
            Session(new DateTime(2026, 1, 5, 0, 0, 0), minutes: 25),
            Session(new DateTime(2026, 1, 8, 12, 0, 0), minutes: 50));

        Assert.Equal(TimeSpan.FromMinutes(75), statistics.ThisWeek);
        Assert.Equal(TimeSpan.FromMinutes(10), statistics.LastWeek);
    }

    [Fact]
    public void SessionOverMidnight_CountsOnItsStartDayButInBothHours()
    {
        FocusStatistics statistics = Create(Session(new DateTime(2026, 1, 7, 23, 50, 0), minutes: 25));

        Assert.Equal(TimeSpan.FromMinutes(25), statistics.GetDay(new DateOnly(2026, 1, 7)));
        Assert.Equal(TimeSpan.Zero, statistics.GetDay(Today));
        Assert.Equal(TimeSpan.FromMinutes(10), statistics.Hours[23]);
        Assert.Equal(TimeSpan.FromMinutes(15), statistics.Hours[0]);
    }

    [Fact]
    public void Hours_SpreadWorkedTimeOverPauses()
    {
        // 09:30-10:30 arası 60 dakikanın 30'u çalışılmış: iki saate de yarısı düşer.
        FocusStatistics statistics = Create(
            Session(new DateTime(2026, 1, 8, 9, 30, 0), minutes: 30, pausedMinutes: 30));

        Assert.Equal(15, statistics.Hours[9].TotalMinutes, precision: 3);
        Assert.Equal(15, statistics.Hours[10].TotalMinutes, precision: 3);
        Assert.Equal(30, statistics.Hours.Sum(hour => hour.TotalMinutes), precision: 3);
    }

    [Fact]
    public void BestHour_IsLongestAndEarlierWinsTie()
    {
        FocusStatistics statistics = Create(
            Session(new DateTime(2026, 1, 8, 21, 0, 0), minutes: 30),
            Session(new DateTime(2026, 1, 7, 10, 0, 0), minutes: 30),
            Session(new DateTime(2026, 1, 6, 8, 0, 0), minutes: 20));

        Assert.Equal(10, statistics.BestHour);
    }

    [Fact]
    public void AverageAndHours_LookAtLast28Days()
    {
        FocusStatistics statistics = Create(
            Session(new DateTime(2025, 12, 11, 23, 0, 0), minutes: 60),
            Session(new DateTime(2025, 12, 12, 9, 0, 0), minutes: 20),
            Session(new DateTime(2026, 1, 8, 9, 0, 0), minutes: 40));

        Assert.Equal(TimeSpan.FromMinutes(30), statistics.AverageSession);
        Assert.Equal(2, statistics.RecentSessions);
        Assert.Equal(TimeSpan.Zero, statistics.Hours[23]);

        // Isı haritası daha geriye bakar, o gün orada durur.
        Assert.Equal(TimeSpan.FromMinutes(60), statistics.GetDay(new DateOnly(2025, 12, 11)));
    }

    [Fact]
    public void Hours_WhenClocksGoForward_SkipMissingHour()
    {
        // Berlin'de 29 Mart 2026'da 02:00'den 03:00'e geçilir: 01:30'da başlayan bir saatlik seans 03:30'da biter.
        TimeZoneInfo berlin = TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin");
        FocusSession session = Session(new DateTimeOffset(2026, 3, 29, 1, 30, 0, TimeSpan.FromHours(1)), minutes: 60);

        FocusStatistics statistics = FocusStatistics.Create([session], new DateOnly(2026, 3, 29), berlin);

        Assert.Equal(TimeSpan.FromMinutes(30), statistics.Hours[1]);
        Assert.Equal(TimeSpan.Zero, statistics.Hours[2]);
        Assert.Equal(TimeSpan.FromMinutes(30), statistics.Hours[3]);
    }

    [Fact]
    public void Hours_FollowHalfHourTimeZones()
    {
        // Hindistan UTC+5:30'dur: 10:00 UTC orada 15:30'dur.
        TimeZoneInfo india = TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata");
        FocusSession session = Session(new DateTimeOffset(2026, 1, 8, 10, 0, 0, TimeSpan.Zero), minutes: 60);

        FocusStatistics statistics = FocusStatistics.Create([session], Today, india);

        Assert.Equal(TimeSpan.FromMinutes(30), statistics.Hours[15]);
        Assert.Equal(TimeSpan.FromMinutes(30), statistics.Hours[16]);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(29.99, 1)]
    [InlineData(30, 2)]
    [InlineData(59.99, 2)]
    [InlineData(60, 3)]
    [InlineData(119.99, 3)]
    [InlineData(120, 4)]
    [InlineData(600, 4)]
    public void HeatLevel_ChangesAtThresholds(double minutes, int level)
    {
        Assert.Equal(level, FocusStatistics.GetHeatLevel(TimeSpan.FromMinutes(minutes)));
    }

    [Fact]
    public void FirstDay_IsMondayOf26WeeksIncludingThisOne()
    {
        DateOnly first = FocusStatistics.GetFirstDay(Today);

        Assert.Equal(new DateOnly(2025, 7, 14), first);
        Assert.Equal(DayOfWeek.Monday, first.DayOfWeek);
    }

    private static FocusStatistics Create(params FocusSession[] sessions) =>
        FocusStatistics.Create(sessions, Today, Istanbul);

    private static FocusSession Session(DateTime localStart, double minutes, double pausedMinutes = 0) =>
        Session(new DateTimeOffset(localStart, TimeSpan.FromHours(3)), minutes, pausedMinutes);

    private static FocusSession Session(DateTimeOffset start, double minutes, double pausedMinutes = 0)
    {
        FocusSession session = new(TimeSpan.FromHours(2), start);
        session.Pause(start);
        session.Resume(start.AddMinutes(pausedMinutes));
        session.End(start.AddMinutes(pausedMinutes + minutes));

        return session;
    }
}
