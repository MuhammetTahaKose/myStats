using System.Globalization;
using MyStats.Domain;

namespace MyStats.App;

/// <summary>
/// Üç kart ve "Günün saatleri". Gün seçiliyse kartlar o günün haftasını, saatler o günü anlatır.
/// Seçim yoksa haftalık toplam bu haftaya, ötekiler son 4 haftaya bakar. Oluştuktan sonra değişmez.
/// </summary>
public class StatisticsSummary
{
    // Windows'un dili ne olursa olsun ay adları Türkçe yazılır.
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    private const string NoValue = "-";

    public StatisticsSummary(FocusStatistics statistics, DateOnly? selectedDay)
    {
        DateOnly monday = LocalDay.GetMonday(selectedDay ?? statistics.Today);
        DateOnly previousMonday = monday.AddDays(-7);
        PeriodStatistics week = statistics.GetWeek(monday);
        string previousWeek = DurationText.Format(statistics.GetWeek(previousMonday).Total);

        WeekTitle = monday == statistics.Monday ? "Bu hafta" : "Seçilen hafta";
        WeekText = DurationText.Format(week.Total);

        // Hesap aynıdır, yalnızca baktığı aralık değişir.
        PeriodStatistics period = selectedDay == null ? statistics.Recent : week;
        PeriodStatistics hours = selectedDay is { } day ? statistics.GetPeriod(day, day) : statistics.Recent;

        AverageText = period.Average is { } average ? DurationText.Format(average) : NoValue;
        BestHourText = period.BestHour is { } hour ? FormatHour(hour) : NoValue;
        HourBars = CreateHourBars(hours);

        if (selectedDay == null)
        {
            WeekNote = $"Geçen hafta {previousWeek}";
            AverageTitle = "Ortalama seans";
            AverageNote = $"Son 4 hafta, {period.Sessions} seans";
            BestHourNote = "Son 4 hafta";
            HoursNote = "";
        }
        else
        {
            string range = DateRangeText.FormatShort(monday, monday.AddDays(6));

            // Haritanın ilk haftasından öncesi okunmaz. "0 dk" yazmak yanlış olurdu.
            bool knowsPreviousWeek = previousMonday >= FocusStatistics.GetFirstDay(statistics.Today);

            WeekNote = knowsPreviousWeek ? $"{range}, önceki hafta {previousWeek}" : range;
            AverageTitle = "Haftalık ortalama seans";
            AverageNote = $"{range}, {period.Sessions} seans";
            BestHourNote = range;
            HoursNote = selectedDay.Value.ToString("d MMMM yyyy", Turkish);
            IsEmptyDay = hours.Total == TimeSpan.Zero;
        }
    }

    public string WeekTitle { get; }

    public string WeekText { get; }

    public string WeekNote { get; }

    public string AverageTitle { get; }

    public string AverageText { get; }

    public string AverageNote { get; }

    public string BestHourText { get; }

    public string BestHourNote { get; }

    /// <summary>Saatlerin hangi güne ait olduğu, seçim yoksa boş.</summary>
    public string HoursNote { get; }

    /// <summary>Günün 24 saati.</summary>
    public IReadOnlyList<ChartBar> HourBars { get; }

    /// <summary>Seçilen günde hiç çalışılmadı mı? O zaman saatler yerine bir açıklama görünür.</summary>
    public bool IsEmptyDay { get; }

    private static List<ChartBar> CreateHourBars(PeriodStatistics period)
    {
        TimeSpan longest = period.Hours.Max();

        return period.Hours.Select((worked, hour) =>
        {
            BarKind kind = worked == TimeSpan.Zero ? BarKind.Empty
                : hour == period.BestHour ? BarKind.Best
                : BarKind.Dim;

            return new ChartBar(
                "", "", ChartBar.GetRatio(worked, longest), kind,
                $"{FormatHour(hour)}: {DurationText.Format(worked)}");
        }).ToList();
    }

    private static string FormatHour(int hour) => $"{hour:00}:00";
}
