using System.Globalization;
using MyStats.Domain;

namespace MyStats.App;

/// <summary>İstatistik ekranında okunacak yazılar ve çizilecek çubuklar. Oluştuktan sonra değişmez.</summary>
public class StatisticsPage
{
    // Windows'un dili ne olursa olsun gün adları Türkçe yazılır.
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    private const string NoValue = "-";

    public StatisticsPage(FocusStatistics statistics)
    {
        HasSessions = statistics.Days.Count > 0;
        WeekText = DurationText.Format(statistics.ThisWeek);
        LastWeekText = $"Geçen hafta {DurationText.Format(statistics.LastWeek)}";
        AverageText = statistics.AverageSession is { } average ? DurationText.Format(average) : NoValue;
        RecentText = $"Son 4 hafta, {statistics.RecentSessions} seans";
        BestHourText = statistics.BestHour is { } hour ? FormatHour(hour) : NoValue;
        DayBars = CreateDayBars(statistics);
        HourBars = CreateHourBars(statistics);
        HeatDays = CreateHeatDays(statistics);
        MonthLabels = CreateMonthLabels(statistics.Today);
        WorkedDaysText = $"{statistics.Days.Count} gün çalışıldı";
    }

    /// <summary>Son 26 haftada biten seans var mı? Yoksa grafikler yerine bir açıklama görünür.</summary>
    public bool HasSessions { get; }

    public string WeekText { get; }

    public string LastWeekText { get; }

    public string AverageText { get; }

    public string RecentText { get; }

    public string BestHourText { get; }

    /// <summary>Bu haftanın yedi günü, pazartesiden pazara.</summary>
    public IReadOnlyList<ChartBar> DayBars { get; }

    /// <summary>Günün 24 saati.</summary>
    public IReadOnlyList<ChartBar> HourBars { get; }

    /// <summary>
    /// Isı haritasının kareleri. Izgara satır satır dolduğu için sıra da öyledir:
    /// önce 26 haftanın pazartesileri, sonra salıları.
    /// </summary>
    public IReadOnlyList<HeatDay> HeatDays { get; }

    /// <summary>Haritanın üstündeki yazılar, her hafta için bir tane. Ay başlamayan haftanınki boştur.</summary>
    public IReadOnlyList<string> MonthLabels { get; }

    public string WorkedDaysText { get; }

    private static List<ChartBar> CreateDayBars(FocusStatistics statistics)
    {
        List<DateOnly> days = Enumerable.Range(0, 7).Select(statistics.Monday.AddDays).ToList();
        TimeSpan longest = days.Max(statistics.GetDay);

        return days.Select(day =>
        {
            TimeSpan worked = statistics.GetDay(day);
            BarKind kind = worked == TimeSpan.Zero ? BarKind.Empty
                : day == statistics.Today ? BarKind.Now
                : BarKind.Normal;

            return new ChartBar(
                day.ToString("ddd", Turkish),
                kind == BarKind.Empty ? "" : ((int)worked.TotalMinutes).ToString(CultureInfo.InvariantCulture),
                GetRatio(worked, longest),
                kind,
                $"{day.ToString("dddd", Turkish)}: {DurationText.Format(worked)}");
        }).ToList();
    }

    private static List<ChartBar> CreateHourBars(FocusStatistics statistics)
    {
        TimeSpan longest = statistics.Hours.Max();

        return statistics.Hours.Select((worked, hour) =>
        {
            BarKind kind = worked == TimeSpan.Zero ? BarKind.Empty
                : hour == statistics.BestHour ? BarKind.Best
                : BarKind.Dim;

            return new ChartBar(
                "", "", GetRatio(worked, longest), kind,
                $"{FormatHour(hour)}: {DurationText.Format(worked)}");
        }).ToList();
    }

    private static List<HeatDay> CreateHeatDays(FocusStatistics statistics)
    {
        DateOnly first = FocusStatistics.GetFirstDay(statistics.Today);
        List<HeatDay> days = [];

        for (int weekday = 0; weekday < 7; weekday++)
        {
            for (int week = 0; week < FocusStatistics.Weeks; week++)
            {
                DateOnly day = first.AddDays(week * 7 + weekday);
                TimeSpan worked = statistics.GetDay(day);

                days.Add(day > statistics.Today
                    ? new HeatDay(null, false, "")
                    : new HeatDay(
                        FocusStatistics.GetHeatLevel(worked),
                        day == statistics.Today,
                        $"{day.ToString("d MMM yyyy", Turkish)}: {DurationText.Format(worked)}"));
            }
        }

        return days;
    }

    private static string[] CreateMonthLabels(DateOnly today)
    {
        DateOnly first = FocusStatistics.GetFirstDay(today);
        string[] labels = new string[FocusStatistics.Weeks];
        Array.Fill(labels, "");

        // Haritanın ilk ayı çoğu zaman haritadan önce başlamıştır, adı yine de ilk haftanın üstünde durur.
        labels[0] = first.ToString("MMM", Turkish);

        DateOnly nextMonth = new DateOnly(first.Year, first.Month, 1).AddMonths(1);

        // Henüz başlamayan ayın adı yazılmaz.
        for (DateOnly month = nextMonth; month <= today; month = month.AddMonths(1))
        {
            // Tarihten sütuna: ilk pazartesiden beri geçen günün 7'ye bölümü haftadır, kalanı haftanın günü olurdu.
            int week = (month.DayNumber - first.DayNumber) / 7;

            // Yıl yalnızca değiştiği yerde yazılır.
            labels[week] = month.ToString(month.Month == 1 ? "MMM yyyy" : "MMM", Turkish);
        }

        return labels;
    }

    // Hiç çalışma yoksa en uzun değer 0'dır ve bölme yapılamaz.
    private static double GetRatio(TimeSpan value, TimeSpan longest) =>
        longest == TimeSpan.Zero ? 0 : value / longest;

    private static string FormatHour(int hour) => $"{hour:00}:00";
}
