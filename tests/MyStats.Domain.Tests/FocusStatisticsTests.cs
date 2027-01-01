namespace MyStats.Domain.Tests;

public class FocusStatisticsTests
{
    private static readonly TimeZoneInfo Istanbul = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

    // Perşembe. Haftası 5 Ocak pazartesi başlar.
    private static readonly DateOnly Today = new(2026, 1, 8);

    [Fact]
    public void NoSessions_GivesEmptyStatistics()
    {
        FocusStatistics statistics = new([], Today, Istanbul);

        Assert.Equal(TimeSpan.Zero, statistics.GetWeek(new DateOnly(2026, 1, 5)).Total);
        Assert.Null(statistics.Recent.Average);
        Assert.Null(statistics.Recent.BestHour);
        Assert.Equal(24, statistics.Recent.Hours.Count);
    }

    [Fact]
    public void Weeks_StartOnMonday()
    {
        FocusStatistics statistics = Create(
            Session(new DateTime(2026, 1, 4, 12, 0, 0), minutes: 10),
            Session(new DateTime(2026, 1, 5, 0, 0, 0), minutes: 25),
            Session(new DateTime(2026, 1, 8, 12, 0, 0), minutes: 50));

        Assert.Equal(TimeSpan.FromMinutes(75), statistics.GetWeek(new DateOnly(2026, 1, 5)).Total);
        Assert.Equal(TimeSpan.FromMinutes(10), statistics.GetWeek(new DateOnly(2025, 12, 29)).Total);
    }

    [Fact]
    public void SessionOverMidnight_CountsOnItsStartDayButInBothHours()
    {
        FocusStatistics statistics = Create(Session(new DateTime(2026, 1, 7, 23, 50, 0), minutes: 25));

        Assert.Equal(TimeSpan.FromMinutes(25), statistics.GetDay(new DateOnly(2026, 1, 7)));
        Assert.Equal(TimeSpan.Zero, statistics.GetDay(Today));
        Assert.Equal(TimeSpan.FromMinutes(10), statistics.Recent.Hours[23]);
        Assert.Equal(TimeSpan.FromMinutes(15), statistics.Recent.Hours[0]);
    }

    [Fact]
    public void Hours_SpreadWorkedTimeOverPauses()
    {
        // 09:30-10:30 arası 60 dakikanın 30'u çalışılmış: iki saate de yarısı düşer.
        FocusStatistics statistics = Create(
            Session(new DateTime(2026, 1, 8, 9, 30, 0), minutes: 30, pausedMinutes: 30));

        Assert.Equal(15, statistics.Recent.Hours[9].TotalMinutes, precision: 3);
        Assert.Equal(15, statistics.Recent.Hours[10].TotalMinutes, precision: 3);
        Assert.Equal(30, statistics.Recent.Hours.Sum(hour => hour.TotalMinutes), precision: 3);
    }

    [Fact]
    public void BestHour_IsLongestAndEarlierWinsTie()
    {
        FocusStatistics statistics = Create(
            Session(new DateTime(2026, 1, 8, 21, 0, 0), minutes: 30),
            Session(new DateTime(2026, 1, 7, 10, 0, 0), minutes: 30),
            Session(new DateTime(2026, 1, 6, 8, 0, 0), minutes: 20));

        Assert.Equal(10, statistics.Recent.BestHour);
    }

    [Fact]
    public void AverageAndHours_LookAtLast28Days()
    {
        FocusStatistics statistics = Create(
            Session(new DateTime(2025, 12, 11, 23, 0, 0), minutes: 60),
            Session(new DateTime(2025, 12, 12, 9, 0, 0), minutes: 20),
            Session(new DateTime(2026, 1, 8, 9, 0, 0), minutes: 40));

        Assert.Equal(TimeSpan.FromMinutes(30), statistics.Recent.Average);
        Assert.Equal(2, statistics.Recent.Sessions);
        Assert.Equal(TimeSpan.Zero, statistics.Recent.Hours[23]);

        // Isı haritası daha geriye bakar, o gün orada durur.
        Assert.Equal(TimeSpan.FromMinutes(60), statistics.GetDay(new DateOnly(2025, 12, 11)));
    }

    [Fact]
    public void Period_IncludesBothEndsAndNothingElse()
    {
        FocusStatistics statistics = Create(
            Session(new DateTime(2025, 12, 28, 23, 59, 0), minutes: 1),
            Session(new DateTime(2025, 12, 29, 0, 0, 0), minutes: 20),
            Session(new DateTime(2026, 1, 4, 23, 50, 0), minutes: 40),
            Session(new DateTime(2026, 1, 5, 0, 0, 0), minutes: 5));

        PeriodStatistics week = statistics.GetWeek(new DateOnly(2025, 12, 29));

        // Pazar 23:50'de başlayan seans pazartesiye taşsa da pazarın haftasındadır.
        Assert.Equal(TimeSpan.FromMinutes(60), week.Total);
        Assert.Equal((2, TimeSpan.FromMinutes(30)), (week.Sessions, week.Average));
        Assert.Equal(week.Total, TimeSpan.FromTicks(Enumerable.Range(0, 7)
            .Sum(day => statistics.GetDay(new DateOnly(2025, 12, 29).AddDays(day)).Ticks)));
    }

    [Fact]
    public void OneDay_KeepsTheHoursAfterMidnight()
    {
        FocusStatistics statistics = Create(
            Session(new DateTime(2026, 1, 6, 23, 50, 0), minutes: 25),
            Session(new DateTime(2026, 1, 7, 9, 0, 0), minutes: 30));

        PeriodStatistics day = statistics.GetPeriod(new DateOnly(2026, 1, 6), new DateOnly(2026, 1, 6));

        Assert.Equal(TimeSpan.FromMinutes(10), day.Hours[23]);
        Assert.Equal(TimeSpan.FromMinutes(15), day.Hours[0]);
        Assert.Equal(TimeSpan.Zero, day.Hours[9]);
        Assert.Equal((0, TimeSpan.FromMinutes(25)), (day.BestHour, day.Total));
    }

    [Fact]
    public void PeriodWithoutSessions_HasNoAverageOrBestHour()
    {
        FocusStatistics statistics = Create(Session(new DateTime(2026, 1, 8, 9, 0, 0), minutes: 30));
        PeriodStatistics day = statistics.GetPeriod(new DateOnly(2026, 1, 7), new DateOnly(2026, 1, 7));

        Assert.Equal((TimeSpan.Zero, 0, null, null), (day.Total, day.Sessions, day.Average, day.BestHour));
    }

    [Fact]
    public void Hours_WhenClocksGoForward_SkipMissingHour()
    {
        // Berlin'de 29 Mart 2026'da 02:00'den 03:00'e geçilir: 01:30'da başlayan bir saatlik seans 03:30'da biter.
        TimeZoneInfo berlin = TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin");
        FocusSession session = Session(new DateTimeOffset(2026, 3, 29, 1, 30, 0, TimeSpan.FromHours(1)), minutes: 60);

        FocusStatistics statistics = new([session], new DateOnly(2026, 3, 29), berlin);

        Assert.Equal(TimeSpan.FromMinutes(30), statistics.Recent.Hours[1]);
        Assert.Equal(TimeSpan.Zero, statistics.Recent.Hours[2]);
        Assert.Equal(TimeSpan.FromMinutes(30), statistics.Recent.Hours[3]);
    }

    [Fact]
    public void Hours_FollowHalfHourTimeZones()
    {
        // Hindistan UTC+5:30'dur: 10:00 UTC orada 15:30'dur.
        TimeZoneInfo india = TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata");
        FocusSession session = Session(new DateTimeOffset(2026, 1, 8, 10, 0, 0, TimeSpan.Zero), minutes: 60);

        FocusStatistics statistics = new([session], Today, india);

        Assert.Equal(TimeSpan.FromMinutes(30), statistics.Recent.Hours[15]);
        Assert.Equal(TimeSpan.FromMinutes(30), statistics.Recent.Hours[16]);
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
        new(sessions, Today, Istanbul);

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
