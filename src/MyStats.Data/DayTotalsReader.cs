using MyStats.Domain;

namespace MyStats.Data;

/// <summary>Bir yerel günün toplamlarını kayıtlardan hesaplar.</summary>
/// <param name="timeZone">Günün hangi anda başlayıp bittiğini belirler.</param>
public class DayTotalsReader(FocusSessionRepository sessions, TaskRepository tasks, TimeZoneInfo timeZone)
{
    public DayTotals Get(DateOnly day)
    {
        DateTimeOffset from = LocalDay.GetStart(day, timeZone);
        DateTimeOffset to = LocalDay.GetStart(day.AddDays(1), timeZone);

        // Süreyi SQL değil, kuralı bilen FocusSession hesaplar.
        long ticks = sessions.GetFinishedStartedBetween(from, to)
            .Sum(session => session.GetWorked(session.EndedAt!.Value).Ticks);

        return new DayTotals(TimeSpan.FromTicks(ticks), tasks.CountCompletedBetween(from, to));
    }
}
