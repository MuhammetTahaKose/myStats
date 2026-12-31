using MyStats.Data;
using MyStats.Domain;

namespace MyStats.App;

/// <summary>İstatistik ekranı. Hesap kayıtlardan yapılır, ekran her açıldığında yenilenir.</summary>
public class StatisticsViewModel(StatisticsReader reader, TimeProvider clock) : ObservableObject
{
    public StatisticsPage Page { get; private set => Set(ref field, value); } = Read(reader, clock);

    public void Reload() => Page = Read(reader, clock);

    private static StatisticsPage Read(StatisticsReader reader, TimeProvider clock) =>
        new(reader.Get(LocalDay.Of(clock.GetUtcNow(), clock.LocalTimeZone)));
}
