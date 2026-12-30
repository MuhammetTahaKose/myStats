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
/// Ana pencere: sayaç ve geçmiş ekranları. Süreyi kendisi hesaplamaz: FocusSession'a sorar ve sonucu gösterir.
/// </summary>
/// <remarks>
/// Seans her değiştiğinde hemen kaydedilir, kapanış beklenmez: zorla kapatılan uygulamada kapanış kodu çalışmaz.
/// </remarks>
public partial class MainWindow : Window
{
    private const int DefaultMinutes = 25;
    private const int MinMinutes = 1;
    private const int MaxMinutes = 180;

    // Pencere bundan genişse geniş pano, darsa tek sütun görünür.
    private const double WideLayoutMinWidth = 840;

    private const int FadeMilliseconds = 250;
    private const int ScreenChangeMilliseconds = 150;
    private const double DimGlowOpacity = 0.5;

    // Süreyi saymaz, yalnızca ekranı saniyede 5 kez yeniler.
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(200) };

    private readonly FocusSessionRepository _repository;
    private readonly SessionFinisher _finisher;

    // Listeye eleman eklenince ekrana haber verir, satır kendiliğinden belirir. En yeni seans baştadır.
    private readonly ObservableCollection<HistoryItem> _history;

    private readonly FrameworkElement _navigationBar;

    // Seans sürerken dikkat dağıtan parçalar gizlidir. null: ekran daha hiç çizilmedi.
    private bool? _isFocusMode;

    private double _progress;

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

        // Küçük ekranda pencere görünen alandan taşmasın.
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        ApplyLayout(Width);

        // Çubuk stilin içinde tanımlıdır, stil uygulanmadan bulunamaz.
        Screens.ApplyTemplate();
        _navigationBar = (FrameworkElement)Screens.Template.FindName("NavigationBar", Screens);

        _timer.Tick += Timer_Tick;
        MinutesBox.Text = DefaultMinutes.ToString(CultureInfo.InvariantCulture);

        // Süresi uygulama kapalıyken dolan seans burada biter, bu yüzden liste daha önce hazırlanır.
        Refresh();
    }

    private void Window_SizeChanged(object sender, SizeChangedEventArgs e) => ApplyLayout(e.NewSize.Width);

    private void Screens_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // Geçmiş listesinde satır seçmek de bu olayı üretir, o zaman ekran değişmemiştir.
        // İlk seçim pencere kurulurken olur, o sırada çubuk henüz bulunmamıştır.
        if (e.OriginalSource != Screens || _navigationBar == null)
        {
            return;
        }

        if (Screens.Template.FindName("PART_SelectedContentHost", Screens) is UIElement screen)
        {
            screen.BeginAnimation(OpacityProperty, null);
            screen.Opacity = 0;
            Motion.Animate(screen, OpacityProperty, to: 1, ScreenChangeMilliseconds);
        }

        UpdateScreen();
    }

    /// <summary>Halkayı ve yazıları pencere genişliğine göre boyutlandırır. Seansa dokunmaz.</summary>
    private void ApplyLayout(double windowWidth)
    {
        bool isWide = windowWidth >= WideLayoutMinWidth;
        double ringSize = isWide ? 300 : 240;

        RingArea.Width = ringSize;
        RingArea.Height = ringSize;
        TimeText.FontSize = isWide ? 72 : 60;
        DrawProgress(_progress);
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
            StatusText.Text = "";
            TimeText.Text = TryReadMinutes(out int minutes)
                ? FormatTime(TimeSpan.FromMinutes(minutes))
                : "--:--";
            DrawProgress(0);
        }
        else
        {
            StatusText.Text = isFinished ? "Tamamlandı" : isPaused ? "Duraklatıldı" : "Odak";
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

        // Geçmiş ekranında çubuk hep durur, yoksa sayaca dönülecek bir yer kalmazdı.
        SetFocusMode(isRunning && TimerScreen.IsSelected);

        // Seans çalışmıyorsa ekranda değişen bir şey yoktur, zamanlayıcı durur.
        _timer.IsEnabled = isRunning;
    }

    /// <summary>Açıkken halka, süre ve düğmeler dışındaki her şey solar, parıltı güçlenir.</summary>
    private void SetFocusMode(bool isOn)
    {
        // Bu metot saniyede 5 kez çağrılır, hareket yalnızca durum değişince başlar.
        if (_isFocusMode == isOn)
        {
            return;
        }

        _isFocusMode = isOn;
        Motion.FadeTo(_navigationBar, isVisible: !isOn, FadeMilliseconds);
        Motion.Animate(Glow, OpacityProperty, to: isOn ? 1 : DimGlowOpacity, FadeMilliseconds);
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
        // Pencere boyutu değişince halka aynı oranla yeniden çizilir.
        _progress = progress;

        // Kesikli çizginin (dash) ilk parçası geçen süre kadardır, ardından halkadan uzun bir boşluk gelir.
        // WPF bu uzunlukları çizgi kalınlığının katı olarak ister.
        double circumference = Math.PI * (RingArea.Width - ProgressRing.StrokeThickness);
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
