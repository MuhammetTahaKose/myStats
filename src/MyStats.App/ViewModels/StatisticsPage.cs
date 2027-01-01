using System.Globalization;
using MyStats.Domain;

namespace MyStats.App;

/// <summary>İstatistik ekranının seçimden etkilenmeyen yazıları ve çizimleri. Oluştuktan sonra değişmez.</summary>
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

    private static List<ChartBar> CreateHourBars(FocusStatistics statistics)
    {
        TimeSpan longest = statistics.Hours.Max();

        return statistics.Hours.Select((worked, hour) =>
        {
            BarKind kind = worked == TimeSpan.Zero ? BarKind.Empty
                : hour == statistics.BestHour ? BarKind.Best
                : BarKind.Dim;

            return new ChartBar(
                "", "", ChartBar.GetRatio(worked, longest), kind,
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
                    ? new HeatDay(null, false, "", null)
                    : new HeatDay(
                        FocusStatistics.GetHeatLevel(worked),
                        day == statistics.Today,
                        $"{day.ToString("d MMM yyyy", Turkish)}: {DurationText.Format(worked)}",
                        day));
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

    private static string FormatHour(int hour) => $"{hour:00}:00";
}
