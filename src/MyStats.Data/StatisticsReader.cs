using MyStats.Domain;

namespace MyStats.Data;

/// <summary>İstatistikleri kayıtlardan hesaplar.</summary>
public class StatisticsReader(FocusSessionRepository sessions, TimeZoneInfo timeZone)
{
    public FocusStatistics Get(DateOnly today) => FocusStatistics.Create(
        sessions.GetFinishedStartedBetween(
            LocalDay.GetStart(FocusStatistics.GetFirstDay(today), timeZone),
            LocalDay.GetStart(today.AddDays(1), timeZone)),
        today,
        timeZone);
}
