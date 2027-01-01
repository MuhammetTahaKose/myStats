using System.Globalization;
using MyStats.Domain;

namespace MyStats.App;

/// <summary>"Günlere göre dakika" grafiği: bir haftanın yedi günü. Oluştuktan sonra değişmez.</summary>
public class WeekChart
{
    // Windows'un dili ne olursa olsun gün ve ay adları Türkçe yazılır.
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    /// <param name="monday">Gösterilecek haftanın ilk günü.</param>
    public WeekChart(FocusStatistics statistics, DateOnly monday)
    {
        Monday = monday;
        RangeText = FormatRange(monday, monday.AddDays(6));
        Bars = CreateBars(statistics, monday);
    }

    public DateOnly Monday { get; }

    /// <summary>Haftanın tarihleri, örneğin "12-18 Ekim 2026".</summary>
    public string RangeText { get; }

    /// <summary>Pazartesiden pazara yedi çubuk.</summary>
    public IReadOnlyList<ChartBar> Bars { get; }

    // Ay veya yıl, yalnızca iki uçta farklıysa iki kez yazılır.
    private static string FormatRange(DateOnly first, DateOnly last)
    {
        string start = first.Year != last.Year ? first.ToString("d MMMM yyyy", Turkish) + " - "
            : first.Month != last.Month ? first.ToString("d MMMM", Turkish) + " - "
            : $"{first.Day}-";

        return start + last.ToString("d MMMM yyyy", Turkish);
    }

    private static List<ChartBar> CreateBars(FocusStatistics statistics, DateOnly monday)
    {
        List<DateOnly> days = Enumerable.Range(0, 7).Select(monday.AddDays).ToList();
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
                ChartBar.GetRatio(worked, longest),
                kind,
                $"{day.ToString("dddd", Turkish)}: {DurationText.Format(worked)}",
                day > statistics.Today ? null : day);
        }).ToList();
    }
}
