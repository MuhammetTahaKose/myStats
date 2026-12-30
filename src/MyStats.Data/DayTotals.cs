namespace MyStats.Data;

/// <summary>Bir günde yapılanlar. Saklanmaz, seans ve görev kayıtlarından hesaplanır (derived state).</summary>
/// <param name="Focus">O gün başlayan ve geçmişe giren seansların çalışma süresi.</param>
/// <param name="CompletedTasks">O gün tamamlanan görevler. Sonradan silinen görev de yapılmış sayılır.</param>
public record DayTotals(TimeSpan Focus, int CompletedTasks);
