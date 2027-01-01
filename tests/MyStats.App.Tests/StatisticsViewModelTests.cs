using System.Globalization;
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
        Assert.Equal(("0 dk", "-", "-"), (Statistics.Summary.WeekText, Statistics.Summary.AverageText, Statistics.Summary.BestHourText));
        Assert.All(Statistics.Week.Bars, bar => Assert.Equal(BarKind.Empty, bar.Kind));
    }

    [Fact]
    public void FinishedSession_AppearsInNumbersAndBars()
    {
        _app.WorkAndEnd(minutes: 25);
        StatisticsPage page = Open();

        Assert.True(page.HasSessions);
        Assert.Equal(("25 dk", "25 dk", "17:00"), (Statistics.Summary.WeekText, Statistics.Summary.AverageText, Statistics.Summary.BestHourText));
        Assert.Equal(new ChartBar("Per", "25", 1, BarKind.Now, "Perşembe: 25 dk", new DateOnly(2026, 1, 1)), Statistics.Week.Bars[3]);
        Assert.Equal(new ChartBar("", "", 1, BarKind.Best, "17:00: 25 dk"), Statistics.Summary.HourBars[17]);
    }

    [Fact]
    public void Bars_AreScaledToTheLongestDay()
    {
        _app.WorkAndEnd(minutes: 20);
        _app.Timer.NewSessionCommand.Execute(null);
        _app.Clock.Advance(minutes: 24 * 60);
        _app.WorkAndEnd(minutes: 10);
        Open();

        Assert.Equal(["Pzt", "Sal", "Çar", "Per", "Cum", "Cmt", "Paz"], Statistics.Week.Bars.Select(bar => bar.Label));
        Assert.Equal((1, BarKind.Normal), (Statistics.Week.Bars[3].Ratio, Statistics.Week.Bars[3].Kind));
        Assert.Equal((0.5, BarKind.Now), (Statistics.Week.Bars[4].Ratio, Statistics.Week.Bars[4].Kind));

        // Çubukların toplamı üstteki sayıya eşittir.
        Assert.Equal("30 dk", Statistics.Summary.WeekText);
    }

    [Fact]
    public void HeatDays_FillWeeksAsColumns()
    {
        _app.WorkAndEnd(minutes: 25);
        IReadOnlyList<HeatDay> days = Open().HeatDays;

        Assert.Equal(7 * 26, days.Count);

        // Son sütun bu haftadır. Perşembe dördüncü satırdır, cuma ve sonrası henüz gelmedi.
        Assert.Equal(new HeatDay(1, true, "1 Oca 2026: 25 dk", new DateOnly(2026, 1, 1)), days[3 * 26 + 25]);
        Assert.Equal(new HeatDay(0, false, "31 Ara 2025: 0 dk", new DateOnly(2025, 12, 31)), days[2 * 26 + 25]);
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
        new(new FocusStatistics([], today, TimeZoneInfo.Utc));

    [Fact]
    public void SelectedDay_ShowsItsWeek()
    {
        WorkOnThreeDays();

        Assert.False(Statistics.HasSelection);
        Assert.Equal(["", "", "", "", "20", "", ""], Statistics.Week.Bars.Select(bar => bar.Text));

        Select(new DateOnly(2026, 1, 2));

        Assert.True(Statistics.HasSelection);
        Assert.Equal("29 Aralık 2025 - 4 Ocak 2026", Statistics.Week.RangeText);
        Assert.Equal(["", "", "", "25", "10", "", ""], Statistics.Week.Bars.Select(bar => bar.Text));

        // Geçmiş haftada bugün yoktur, kırmızı çubuk da olmaz.
        Assert.DoesNotContain(Statistics.Week.Bars, bar => bar.Kind == BarKind.Now);
    }

    [Fact]
    public void SelectingTheSameDayAgain_ReturnsToThisWeek()
    {
        WorkOnThreeDays();
        Select(new DateOnly(2026, 1, 1));
        Select(new DateOnly(2026, 1, 1));

        Assert.Null(Statistics.SelectedDay);
        Assert.Equal(new DateOnly(2026, 1, 5), Statistics.Week.Monday);
    }

    [Fact]
    public void ClearingAndReopening_ReturnToThisWeek()
    {
        WorkOnThreeDays();

        Select(new DateOnly(2026, 1, 1));
        Statistics.ClearSelectionCommand.Execute(null);
        Assert.Equal((null, new DateOnly(2026, 1, 5)), (Statistics.SelectedDay, Statistics.Week.Monday));

        Select(new DateOnly(2026, 1, 1));
        Statistics.Reload();
        Assert.Equal((null, new DateOnly(2026, 1, 5)), (Statistics.SelectedDay, Statistics.Week.Monday));
    }

    [Fact]
    public void AnotherDayOfTheSameWeek_KeepsTheChart()
    {
        WorkOnThreeDays();
        Select(new DateOnly(2026, 1, 1));
        WeekChart week = Statistics.Week;
        Select(new DateOnly(2026, 1, 2));

        // Çubuklar yeniden kurulsaydı basılan günün klavye odağı kaybolurdu.
        Assert.Same(week, Statistics.Week);
        Assert.Equal(new DateOnly(2026, 1, 2), Statistics.SelectedDay);
    }

    [Fact]
    public void DaysThatHaveNotCome_CannotBeSelected()
    {
        StatisticsPage page = Open();

        // Bugün perşembe: cuma, cumartesi ve pazar iki yerde de seçilecek bir gün taşımaz.
        Assert.Equal(3, Statistics.Week.Bars.Count(bar => bar.Day == null));
        Assert.All(Statistics.Week.Bars.Skip(4), bar => Assert.Null(bar.Day));
        Assert.All(page.HeatDays, day => Assert.Equal(day.Level == null, day.Day == null));
    }

    [Fact]
    public void WithoutSelection_CardsLookAtThisWeekAndLast4Weeks()
    {
        WorkOnThreeDays();

        // 20 dakika bu hafta, 25 ve 10 dakika geçen hafta çalışıldı.
        AssertGeneralCards();
    }

    [Fact]
    public void SelectedDay_MovesCardsToItsWeekAndHoursToTheDay()
    {
        WorkOnThreeDays();
        Select(new DateOnly(2026, 1, 2));

        AssertCards(
            "Seçilen hafta", "35 dk", "29 Ara - 4 Oca, önceki hafta 0 dk",
            "Haftalık ortalama seans", "17 dk", "29 Ara - 4 Oca, 2 seans", "29 Ara - 4 Oca");

        // Karttaki toplam, çubukların toplamıdır. Saatler ise yalnızca 2 Ocak'ın 10 dakikasıdır.
        Assert.Equal(35, Statistics.Week.Bars.Sum(bar => bar.Text == "" ? 0 : int.Parse(bar.Text, CultureInfo.InvariantCulture)));
        Assert.Equal("2 Ocak 2026", Statistics.Summary.HoursNote);
        Assert.Equal("17:00: 10 dk", Assert.Single(Statistics.Summary.HourBars, bar => bar.Kind != BarKind.Empty).Description);
    }

    [Fact]
    public void SelectedDayOfThisWeek_KeepsTheTitle()
    {
        WorkOnThreeDays();
        Select(new DateOnly(2026, 1, 9));

        Assert.Equal(("Bu hafta", "5-11 Ocak, önceki hafta 35 dk"), (Statistics.Summary.WeekTitle, Statistics.Summary.WeekNote));
    }

    [Fact]
    public void DayWithoutWork_IsExplainedButItsWeekIsShown()
    {
        WorkOnThreeDays();
        Select(new DateOnly(2026, 1, 3));

        Assert.True(Statistics.Summary.IsEmptyDay);
        Assert.Equal("35 dk", Statistics.Summary.WeekText);
    }

    [Fact]
    public void FirstWeekOfTheMap_HasNoComparison()
    {
        Open();
        DateOnly first = FocusStatistics.GetFirstDay(new DateOnly(2026, 1, 1));

        Select(first);
        Assert.Equal("7-13 Temmuz", Statistics.Summary.WeekNote);

        Select(first.AddDays(7));
        Assert.Equal("14-20 Temmuz, önceki hafta 0 dk", Statistics.Summary.WeekNote);
    }

    [Fact]
    public void ClearingTheSelection_BringsTheGeneralCardsBack()
    {
        WorkOnThreeDays();
        Select(new DateOnly(2026, 1, 3));
        Statistics.ClearSelectionCommand.Execute(null);

        AssertGeneralCards();
    }

    private void AssertGeneralCards()
    {
        AssertCards("Bu hafta", "20 dk", "Geçen hafta 35 dk", "Ortalama seans", "18 dk", "Son 4 hafta, 3 seans", "Son 4 hafta");
        Assert.Equal(("", false), (Statistics.Summary.HoursNote, Statistics.Summary.IsEmptyDay));
    }

    private void AssertCards(params string[] expected)
    {
        StatisticsSummary summary = Statistics.Summary;
        string[] actual =
        [
            summary.WeekTitle, summary.WeekText, summary.WeekNote,
            summary.AverageTitle, summary.AverageText, summary.AverageNote, summary.BestHourNote,
        ];

        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData("2026-10-12", "12-18 Ekim 2026")]
    [InlineData("2026-09-28", "28 Eylül - 4 Ekim 2026")]
    [InlineData("2026-12-28", "28 Aralık 2026 - 3 Ocak 2027")]
    public void RangeText_RepeatsOnlyWhatChanges(string monday, string expected)
    {
        DateOnly day = DateOnly.Parse(monday, CultureInfo.InvariantCulture);

        Assert.Equal(expected, new WeekChart(new FocusStatistics([], day, TimeZoneInfo.Utc), day).RangeText);
    }

    private StatisticsViewModel Statistics => _app.Main.Statistics;

    private void Select(DateOnly day) => Statistics.SelectDayCommand.Execute(day);

    /// <summary>1 Ocak perşembe 25, 2 Ocak cuma 10 ve sonraki cuma 20 dakika çalışır. Bugün 9 Ocak olur.</summary>
    private void WorkOnThreeDays()
    {
        _app.WorkAndEnd(minutes: 25);
        _app.Timer.NewSessionCommand.Execute(null);
        _app.Clock.Advance(minutes: 24 * 60);
        _app.WorkAndEnd(minutes: 10);
        _app.Timer.NewSessionCommand.Execute(null);
        _app.Clock.Advance(minutes: 7 * 24 * 60);
        _app.WorkAndEnd(minutes: 20);
        Statistics.Reload();
    }

    private StatisticsPage Open()
    {
        Statistics.Reload();
        return Statistics.Page;
    }
}
