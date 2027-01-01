using MyStats.Data;
using MyStats.Domain;

namespace MyStats.App;

/// <summary>İstatistik ekranı. Hesap kayıtlardan yapılır, ekran her açıldığında yenilenir.</summary>
public class StatisticsViewModel : ObservableObject
{
    private readonly StatisticsReader _reader;
    private readonly TimeProvider _clock;
    private FocusStatistics _statistics;

    public StatisticsViewModel(StatisticsReader reader, TimeProvider clock)
    {
        _reader = reader;
        _clock = clock;
        _statistics = Read();
        Page = new StatisticsPage(_statistics);
        Week = new WeekChart(_statistics, _statistics.Monday);
        Summary = new StatisticsSummary(_statistics, selectedDay: null);
        SelectDayCommand = new RelayCommand<DateOnly>(day => SelectedDay = day == SelectedDay ? null : day);
        ClearSelectionCommand = new RelayCommand(() => SelectedDay = null);
    }

    /// <summary>Seçimden etkilenmeyen bölümler.</summary>
    public StatisticsPage Page { get; private set => Set(ref field, value); }

    /// <summary>Seçili günün haftası, seçim yoksa bu hafta.</summary>
    public WeekChart Week { get; private set => Set(ref field, value); }

    /// <summary>Kartlar ve günün saatleri. Seçim yoksa genel durumu anlatır.</summary>
    public StatisticsSummary Summary { get; private set => Set(ref field, value); }

    /// <summary>
    /// Tıklanan gün, seçim yoksa null. Yalnızca burada tutulur: harita ve grafik onu izler, kendi kopyalarını saklamaz.
    /// </summary>
    public DateOnly? SelectedDay
    {
        get;
        private set
        {
            if (Set(ref field, value))
            {
                Notify(nameof(HasSelection));
                ShowWeek();
                Summary = new StatisticsSummary(_statistics, value);
            }
        }
    }

    public bool HasSelection => SelectedDay != null;

    /// <summary>Günü seçer. Gün zaten seçiliyse seçimi kaldırır.</summary>
    public RelayCommand<DateOnly> SelectDayCommand { get; }

    public RelayCommand ClearSelectionCommand { get; }

    /// <summary>Kayıtları yeniden okur ve genel görünüme döner.</summary>
    public void Reload()
    {
        SelectedDay = null;
        _statistics = Read();
        Page = new StatisticsPage(_statistics);
        Week = new WeekChart(_statistics, _statistics.Monday);
        Summary = new StatisticsSummary(_statistics, selectedDay: null);
    }

    // Aynı haftada başka gün seçilince çubuklar yeniden kurulmaz, klavye odağı da basılan günde kalır.
    private void ShowWeek()
    {
        DateOnly monday = LocalDay.GetMonday(SelectedDay ?? _statistics.Today);

        if (monday != Week.Monday)
        {
            Week = new WeekChart(_statistics, monday);
        }
    }

    private FocusStatistics Read() => _reader.Get(LocalDay.Of(_clock.GetUtcNow(), _clock.LocalTimeZone));
}
