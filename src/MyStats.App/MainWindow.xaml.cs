using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Data.Sqlite;
using MyStats.Data;
using MyStats.Domain;

namespace MyStats.App;

/// <summary>
/// Sayaç ve geçmiş ekranı. Süreyi kendisi hesaplamaz: FocusSession'a sorar ve sonucu gösterir.
/// </summary>
/// <remarks>
/// Seans her değiştiğinde hemen kaydedilir, kapanış beklenmez: zorla kapatılan uygulamada kapanış kodu çalışmaz.
/// </remarks>
public partial class MainWindow : Window
{
    private const int DefaultMinutes = 25;
    private const int MinMinutes = 1;
    private const int MaxMinutes = 180;

    // Süreyi saymaz, yalnızca ekranı saniyede 5 kez yeniler.
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(200) };

    private readonly FocusSessionRepository _repository;
    private readonly SessionFinisher _finisher;

    // Listeye eleman eklenince ekrana haber verir, satır kendiliğinden belirir. En yeni seans baştadır.
    private readonly ObservableCollection<HistoryItem> _history;

    // Seans yoksa null olur, ekran "Hazır" durumundadır.
    private FocusSession? _session;

    /// <param name="repository">Seansların kaydedileceği yer.</param>
    /// <param name="finisher">Biten seansı XP'siyle birlikte kaydeden sınıf.</param>
    /// <param name="activeSession">Önceki açılıştan yarım kalan seans, yoksa null.</param>
    /// <param name="finishedSessions">Geçmişte gösterilecek seanslar, en yeniden eskiye.</param>
    public MainWindow(
        FocusSessionRepository repository,
        SessionFinisher finisher,
        FocusSession? activeSession,
        IReadOnlyList<FocusSession> finishedSessions)
    {
        InitializeComponent();

        _repository = repository;
        _finisher = finisher;
        _session = activeSession;
        _history = new ObservableCollection<HistoryItem>(
            finishedSessions.Select(session => new HistoryItem(session)));
        HistoryList.ItemsSource = _history;
        _timer.Tick += Timer_Tick;
        MinutesBox.Text = DefaultMinutes.ToString(CultureInfo.InvariantCulture);

        // Süresi uygulama kapalıyken dolan seans burada biter, bu yüzden liste daha önce hazırlanır.
        Refresh();
    }

    private void Timer_Tick(object? sender, EventArgs e) => Refresh();

    private void MinutesBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        ErrorText.Text = "";
        UpdateScreen();
    }

    private void StartButton_Click(object sender, RoutedEventArgs e)
    {
        if (!TryReadMinutes(out int minutes))
        {
            ErrorText.Text = $"{MinMinutes} ile {MaxMinutes} arasında bir tam sayı yazın.";
            return;
        }

        DateTimeOffset now = DateTimeOffset.UtcNow;
        FocusSession session = new(TimeSpan.FromMinutes(minutes), now);

        // Kaydedilemeyen seans başlatılmaz.
        if (TrySave(() => _repository.Add(session, now)))
        {
            _session = session;
            Refresh();
        }
    }

    private void PauseButton_Click(object sender, RoutedEventArgs e)
    {
        ChangeSession((session, now) => session.Pause(now), _repository.Update);
        Refresh();
    }

    private void ResumeButton_Click(object sender, RoutedEventArgs e)
    {
        ChangeSession((session, now) => session.Resume(now), _repository.Update);
        Refresh();
    }

    private void EndButton_Click(object sender, RoutedEventArgs e)
    {
        // Kaydedilemezse seans ekranda kalır, düğmeye yeniden basılabilir.
        if (EndSession())
        {
            ReturnToReady();
        }
    }

    private void NewSessionButton_Click(object sender, RoutedEventArgs e) => ReturnToReady();

    private void ReturnToReady()
    {
        _session = null;
        Refresh();
    }

    /// <summary>Seansı değiştirir ve son durumunu verilen yolla kaydeder. Kaydedilemezse false döner.</summary>
    private bool ChangeSession(
        Action<FocusSession, DateTimeOffset> change,
        Action<FocusSession, DateTimeOffset> save)
    {
        if (_session == null)
        {
            return false;
        }

        FocusSession session = _session;
        DateTimeOffset now = DateTimeOffset.UtcNow;
        change(session, now);

        return TrySave(() => save(session, now));
    }

    /// <summary>
    /// Seansı bitirir, XP'siyle birlikte kaydeder ve geçmiş listesine ekler. Kaydedilemezse listeye eklemez, false döner.
    /// </summary>
    private bool EndSession()
    {
        if (_session == null || !ChangeSession((session, now) => session.End(now), _finisher.Finish))
        {
            return false;
        }

        // 1 dakikadan kısa çalışılan seans geçmişe girmez.
        if (_session.BelongsInHistory)
        {
            _history.Insert(0, new HistoryItem(_session));
        }

        return true;
    }

    private static bool TrySave(Action save)
    {
        try
        {
            save();
            return true;
        }
        catch (SqliteException error)
        {
            MessageBox.Show(
                "Son işlem kaydedilemedi. Uygulamayı şimdi kapatırsanız bu işlem kaybolur.\n\n" +
                $"Neden: {error.Message}",
                "myStats",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return false;
        }
    }

    /// <summary>Süresi dolan seansı bitirip kaydeder, ardından ekranı yeniler.</summary>
    private void Refresh()
    {
        // EndedAt dolunca koşul bir daha sağlanmaz, bu yüzden bitiş yalnızca bir kez yazılır.
        // Süre uygulama kapalıyken dolduysa da buradan geçer: End, bitişi sürenin dolduğu an olarak hesaplar.
        if (_session is { EndedAt: null } && _session.IsFinished(DateTimeOffset.UtcNow))
        {
            EndSession();
        }

        UpdateScreen();
    }

    /// <summary>Ekrandaki her şeyi seansın o anki durumuna göre yeniden yazar.</summary>
    private void UpdateScreen()
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;

        // Aynı anda bu dört durumdan yalnızca biri doğrudur.
        bool isReady = _session == null;
        bool isFinished = _session != null && _session.IsFinished(now);
        bool isPaused = _session != null && !isFinished && _session.IsPaused;
        bool isRunning = _session != null && !isFinished && !isPaused;

        if (_session == null)
        {
            StatusText.Text = "Hazır";
            TimeText.Text = TryReadMinutes(out int minutes)
                ? FormatTime(TimeSpan.FromMinutes(minutes))
                : "--:--";
            DrawProgress(0);
        }
        else
        {
            StatusText.Text = isFinished ? "Seans tamamlandı" : isPaused ? "Duraklatıldı" : "Odaklanıyorsun";
            TimeText.Text = FormatTime(_session.GetRemaining(now));
            DrawProgress(_session.GetProgress(now));
        }

        RingArea.Opacity = isPaused ? 0.5 : 1;

        // Hidden yeri korur, Collapsed yeri de bırakır.
        DurationPanel.Visibility = isReady ? Visibility.Visible : Visibility.Hidden;
        ShowIf(StartButton, isReady);
        ShowIf(PauseButton, isRunning);
        ShowIf(ResumeButton, isPaused);
        ShowIf(EndButton, isRunning || isPaused);
        ShowIf(NewSessionButton, isFinished);

        // Seans çalışmıyorsa ekranda değişen bir şey yoktur, zamanlayıcı durur.
        _timer.IsEnabled = isRunning;
    }

    private bool TryReadMinutes(out int minutes)
    {
        // NumberStyles.None yalnızca rakam kabul eder: "-5" ve "2,5" geçersizdir.
        bool isNumber = int.TryParse(
            MinutesBox.Text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out minutes);

        return isNumber && minutes >= MinMinutes && minutes <= MaxMinutes;
    }

    private void DrawProgress(double progress)
    {
        // Kesikli çizginin (dash) ilk parçası geçen süre kadardır, ardından halkadan uzun bir boşluk gelir.
        // WPF bu uzunlukları çizgi kalınlığının katı olarak ister.
        double circumference = Math.PI * (ProgressRing.Width - ProgressRing.StrokeThickness);
        double fullLength = circumference / ProgressRing.StrokeThickness;

        ProgressRing.StrokeDashArray = new DoubleCollection { fullLength * progress, fullLength * 2 };
        ProgressRing.Visibility = progress > 0 ? Visibility.Visible : Visibility.Hidden;
    }

    private static void ShowIf(UIElement element, bool condition)
    {
        element.Visibility = condition ? Visibility.Visible : Visibility.Collapsed;
    }

    private static string FormatTime(TimeSpan time)
    {
        // Yukarı yuvarlanır: seans 25:00'dan başlar, 00:00 ancak süre gerçekten bitince görünür.
        int totalSeconds = (int)Math.Ceiling(time.TotalSeconds);

        return $"{totalSeconds / 60:00}:{totalSeconds % 60:00}";
    }
}
