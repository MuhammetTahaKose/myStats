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

    private StatisticsPage Open()
    {
        _app.Main.Statistics.Reload();
        return _app.Main.Statistics.Page;
    }
}
