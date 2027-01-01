using MyStats.Domain;

namespace MyStats.App.Tests;

public class StatisticsViewModelTests : IDisposable
{
    // 1 Ocak 2026 perşembedir, saat 17:00.
    private readonly TestApp _app = new();

    public void Dispose() => _app.Dispose();

    [Fact]
    public void WithoutSessions_ShowsExplanationInsteadOfCharts()
    {
        StatisticsPage page = Open();

        Assert.False(page.HasSessions);
        Assert.Equal(("0 dk", "-", "-"), (page.WeekText, page.AverageText, page.BestHourText));
        Assert.All(page.DayBars, bar => Assert.Equal(BarKind.Empty, bar.Kind));
    }

    [Fact]
    public void FinishedSession_AppearsInNumbersAndBars()
    {
        _app.WorkAndEnd(minutes: 25);
        StatisticsPage page = Open();

        Assert.True(page.HasSessions);
        Assert.Equal(("25 dk", "25 dk", "17:00"), (page.WeekText, page.AverageText, page.BestHourText));
        Assert.Equal(new ChartBar("Per", "25", 1, BarKind.Now, "Perşembe: 25 dk"), page.DayBars[3]);
        Assert.Equal(new ChartBar("", "", 1, BarKind.Best, "17:00: 25 dk"), page.HourBars[17]);
    }

    [Fact]
    public void Bars_AreScaledToTheLongestDay()
    {
        _app.WorkAndEnd(minutes: 20);
        _app.Timer.NewSessionCommand.Execute(null);
        _app.Clock.Advance(minutes: 24 * 60);
        _app.WorkAndEnd(minutes: 10);
        StatisticsPage page = Open();

        Assert.Equal(["Pzt", "Sal", "Çar", "Per", "Cum", "Cmt", "Paz"], page.DayBars.Select(bar => bar.Label));
        Assert.Equal((1, BarKind.Normal), (page.DayBars[3].Ratio, page.DayBars[3].Kind));
        Assert.Equal((0.5, BarKind.Now), (page.DayBars[4].Ratio, page.DayBars[4].Kind));

        // Çubukların toplamı üstteki sayıya eşittir.
        Assert.Equal("30 dk", page.WeekText);
    }

    [Fact]
    public void HeatDays_FillWeeksAsColumns()
    {
        _app.WorkAndEnd(minutes: 25);
        IReadOnlyList<HeatDay> days = Open().HeatDays;

        Assert.Equal(7 * 26, days.Count);

        // Son sütun bu haftadır. Perşembe dördüncü satırdır, cuma ve sonrası henüz gelmedi.
        Assert.Equal(new HeatDay(1, true, "1 Oca 2026: 25 dk"), days[3 * 26 + 25]);
        Assert.Equal(new HeatDay(0, false, "31 Ara 2025: 0 dk"), days[2 * 26 + 25]);
        Assert.Null(days[4 * 26 + 25].Level);
        Assert.Equal("7 Tem 2025: 0 dk", days[0].Description);
        Assert.Equal(3, days.Count(day => day.Level == null));
    }

    [Fact]
    public void MonthLabels_StandAboveTheWeekWhereTheMonthStarts()
    {
        // 1 Ocak 2027 cuma: harita 6 Temmuz 2026 pazartesi başlar, yeni yıl son haftaya düşer.
        Assert.Equal(
            [(0, "Tem"), (3, "Ağu"), (8, "Eyl"), (12, "Eki"), (16, "Kas"), (21, "Ara"), (25, "Oca 2027")],
            GetMonthLabels(new DateOnly(2027, 1, 1)));
    }

    [Fact]
    public void MonthLabels_LeaveOutTheMonthThatHasNotStarted()
    {
        // 31 Aralık perşembe aynı haftadadır ama ocak henüz başlamadı.
        Assert.Equal((21, "Ara"), GetMonthLabels(new DateOnly(2026, 12, 31))[^1]);
    }

    [Fact]
    public void MonthLabels_ShowTheYearOnlyWhereItChanges()
    {
        // 15 Mayıs 2027 cumartesi: harita 16 Kasım 2026'da başlar.
        Assert.Equal(
            ["Kas", "Ara", "Oca 2027", "Şub", "Mar", "Nis", "May"],
            GetMonthLabels(new DateOnly(2027, 5, 15)).Select(label => label.Text));
    }

    [Fact]
    public void MonthLabels_MatchTheSquaresBelowThem()
    {
        // İki yıl boyunca her gün: adın altındaki sütunda o ayın bir günü bulunur, ilk sütun dışında ilk günü.
        for (DateOnly today = new(2026, 1, 1); today.Year < 2028; today = today.AddDays(1))
        {
            StatisticsPage page = CreatePage(today);

            foreach ((int week, string text) in GetMonthLabels(today))
            {
                string month = text[..3];
                IEnumerable<string> days = Enumerable.Range(0, 7).Select(weekday => page.HeatDays[weekday * 26 + week].Description);

                Assert.Contains(days, day => week == 0 ? day.Contains($" {month} ") : day.StartsWith($"1 {month} "));
            }
        }
    }

    private static List<(int Week, string Text)> GetMonthLabels(DateOnly today) =>
        CreatePage(today).MonthLabels
            .Select((text, week) => (week, text))
            .Where(label => label.text != "")
            .ToList();

    private static StatisticsPage CreatePage(DateOnly today) =>
        new(FocusStatistics.Create([], today, TimeZoneInfo.Utc));

    private StatisticsPage Open()
    {
        _app.Main.Statistics.Reload();
        return _app.Main.Statistics.Page;
    }
}
