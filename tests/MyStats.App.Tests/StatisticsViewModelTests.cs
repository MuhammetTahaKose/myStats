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

    private StatisticsPage Open()
    {
        _app.Main.Statistics.Reload();
        return _app.Main.Statistics.Page;
    }
}
