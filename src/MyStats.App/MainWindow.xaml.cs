using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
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
    private const int RewardMilliseconds = 600;
    private const double DimGlowOpacity = 0.5;

    // Animasyon yalnızca dependency property'leri değiştirebilir, bu yüzden iki değer böyle tanımlanır.
    // Değer her değiştiğinde yanındaki metot çalışır ve ekranı yeniler.
    private static readonly DependencyProperty RingProgressProperty = DependencyProperty.Register(
        "RingProgress", typeof(double), typeof(MainWindow),
        new PropertyMetadata(0.0, (window, _) => ((MainWindow)window).DrawRing()));

    private static readonly DependencyProperty ShownXpProperty = DependencyProperty.Register(
        "ShownXp", typeof(double), typeof(MainWindow),
        new PropertyMetadata(0.0, (window, _) => ((MainWindow)window).DrawGainedXp()));

    // Süreyi saymaz, yalnızca ekranı saniyede 5 kez yeniler.
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(200) };

    private readonly FocusSessionRepository _repository;
    private readonly SessionFinisher _finisher;
    private readonly XpRepository _xpRepository;

    // Uygulama gece yarısından sonra açık kalırsa seri ve "bugün" bilgisi yenilensin diye.
    private readonly DispatcherTimer _dayTimer = new() { Interval = TimeSpan.FromSeconds(30) };

    // Listeye eleman eklenince ekrana haber verir, satır kendiliğinden belirir. En yeni seans baştadır.
    private readonly ObservableCollection<HistoryItem> _history;

    private readonly FrameworkElement _navigationBar;

    // Seans sürerken dikkat dağıtan parçalar gizlidir. null: ekran daha hiç çizilmedi.
    private bool? _isFocusMode;

    private bool _isWide;
    private bool? _isGlowStrong;
    private XpSnapshot _xp;
    private DateOnly _shownDay;

    // Ekranın durumu bu iki alandan çıkar. İkisi de null ise ekran hazırdır, aynı anda ikisi birden dolu olmaz.
    private FocusSession? _session;
    private SessionSummary? _summary;

    /// <param name="repository">Seansların kaydedileceği yer.</param>
    /// <param name="finisher">Biten seansı XP'siyle birlikte kaydeden sınıf.</param>
    /// <param name="xpRepository">XP'nin her seanstan sonra yeniden okunacağı yer.</param>
    /// <param name="activeSession">Önceki açılıştan yarım kalan seans, yoksa null.</param>
    /// <param name="finishedSessions">Geçmişte gösterilecek seanslar, en yeniden eskiye.</param>
    /// <param name="xp">Açılıştaki toplam XP ve çalışılan günler.</param>
    public MainWindow(
        FocusSessionRepository repository,
        SessionFinisher finisher,
        XpRepository xpRepository,
        FocusSession? activeSession,
        IReadOnlyList<FocusSession> finishedSessions,
        XpSnapshot xp)
    {
        InitializeComponent();

        _repository = repository;
        _finisher = finisher;
        _xpRepository = xpRepository;
        _xp = xp;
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
        _dayTimer.Tick += DayTimer_Tick;
        _dayTimer.Start();
        ShowStatus();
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
        _isWide = isWide;
        double ringSize = isWide ? 300 : 240;

        RingArea.Width = ringSize;
        RingArea.Height = ringSize;
        SetTimeFontSize();

        // Dar pencerede sütun küçültüldüğü için cümle bir boy büyük yazılır.
        NextStepText.FontSize = isWide ? 13 : 15;

        // Genişken seviye köşede durur ve halka bütün alanın ortasındadır, darken seviye halkanın üstünde yer kaplar.
        StatusPanel.Width = isWide ? 230 : double.NaN;
        StatusPanel.HorizontalAlignment = isWide ? HorizontalAlignment.Right : HorizontalAlignment.Stretch;
        StatusPanel.VerticalAlignment = VerticalAlignment.Top;
        StatusPanel.Margin = isWide ? new Thickness(0, 28, 32, 0) : new Thickness(24, 14, 24, 0);
        Grid.SetRowSpan(StatusPanel, isWide ? 2 : 1);
        Grid.SetRow(TimerColumn, isWide ? 0 : 1);
        Grid.SetRowSpan(TimerColumn, isWide ? 2 : 1);

        // Darken seri, seviyeyle aynı satırın sağına geçer.
        Grid.SetColumnSpan(LevelLine, isWide ? 2 : 1);
        Grid.SetRow(StreakLine, isWide ? 2 : 0);
        Grid.SetColumn(StreakLine, isWide ? 0 : 1);
        Grid.SetColumnSpan(StreakLine, isWide ? 2 : 1);
        StreakLine.HorizontalAlignment = isWide ? HorizontalAlignment.Stretch : HorizontalAlignment.Right;
        StreakLine.Margin = new Thickness(0, isWide ? 12 : 0, 0, 0);

        DrawRing();
    }

    // Özetteki "1 sa 28 dk" yazısı "25:00"dan uzundur, halkaya sığması için küçülür.
    private void SetTimeFontSize() => TimeText.FontSize = (_summary != null, _isWide) switch
    {
        (true, true) => 48,
        (true, false) => 40,
        (false, true) => 72,
        (false, false) => 60,
    };

    private void DayTimer_Tick(object? sender, EventArgs e)
    {
        if (GetToday() != _shownDay)
        {
            ShowStatus();
        }
    }

    /// <summary>Seviyeyi, seriyi ve sıradaki adımı okunmuş XP kayıtlarından yeniden yazar.</summary>
    private void ShowStatus()
    {
        _shownDay = GetToday();
        TimerBoard.DataContext = new PlayerStatus(_xp, _shownDay, _summary);
    }

    private static DateOnly GetToday() => LocalDay.Of(DateTimeOffset.UtcNow, TimeZoneInfo.Local);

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
        EndSession();
        UpdateScreen();
    }

    private void NewSessionButton_Click(object sender, RoutedEventArgs e)
    {
        _summary = null;
        Motion.Set(NewXpBar, RangeBase.ValueProperty, 0.0);
        ShowStatus();
        UpdateScreen();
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
    /// Seansı bitirir, XP'siyle birlikte kaydeder, geçmişe ekler ve özetini gösterir.
    /// Kaydedilemezse seans ekranda kalır, Bitir düğmesine yeniden basılabilir.
    /// </summary>
    private void EndSession()
    {
        int totalXpBefore = _xp.TotalXp;

        if (_session == null || !ChangeSession((session, now) => session.End(now), FinishAndReadXp))
        {
            return;
        }

        // 1 dakikadan kısa çalışılan seans geçmişe girmez ve özet göstermez, ekran başa döner.
        if (_session.BelongsInHistory)
        {
            _history.Insert(0, new HistoryItem(_session));
            _summary = SessionSummary.Create(_session, totalXpBefore, _xp.TotalXp);
        }

        _session = null;
        ShowStatus();

        if (_summary != null)
        {
            PlaySummary(_summary);
        }
    }

    /// <summary>Özetin hareketlerini bir kez başlatır. Animasyonlar kapalıysa son durum doğrudan görünür.</summary>
    private void PlaySummary(SessionSummary summary)
    {
        Motion.Animate(this, RingProgressProperty, to: 1, FadeMilliseconds);
        Motion.Animate(this, ShownXpProperty, to: summary.GainedXp, RewardMilliseconds, from: 0);
        Motion.Animate(
            NewXpBar, RangeBase.ValueProperty, to: summary.After.Ratio, RewardMilliseconds, from: summary.OldRatio);

        // Önceki özetin sayısı aynıysa değer değişmez ve yazı kendiliğinden yenilenmez.
        DrawGainedXp();

        if (summary.IsLevelUp && Motion.IsEnabled)
        {
            ((Storyboard)Resources["LevelUpWave"]).Begin(this);
        }
    }

    // Okuma hata verirse seans bitmemiş gibi ekranda kalır ve düğmeye yeniden basılabilir.
    // Finish tekrarlanınca ikinci kez XP yazmaz.
    private void FinishAndReadXp(FocusSession session, DateTimeOffset now)
    {
        _finisher.Finish(session, now);
        _xp = _xpRepository.GetSnapshot();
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

        // Aynı anda bu beş durumdan yalnızca biri doğrudur. isFinished, süresi dolan seans kaydedilemezse görülür.
        bool isSummary = _summary != null;
        bool isReady = _session == null && !isSummary;
        bool isFinished = _session != null && _session.IsFinished(now);
        bool isPaused = _session != null && !isFinished && _session.IsPaused;
        bool isRunning = _session != null && !isFinished && !isPaused;

        if (_summary != null)
        {
            // Halkayı PlaySummary doldurur, burada dokunulmaz.
            StatusText.Text = _summary.IsCompleted ? "Tamamlandı" : "Erken bitti";
            TimeText.Text = DurationText.Format(_summary.Worked);
        }
        else if (_session == null)
        {
            StatusText.Text = "";
            TimeText.Text = TryReadMinutes(out int minutes)
                ? FormatTime(TimeSpan.FromMinutes(minutes))
                : "--:--";
            Motion.Set(this, RingProgressProperty, 0.0);
        }
        else
        {
            StatusText.Text = isFinished ? "Kaydedilemedi" : isPaused ? "Duraklatıldı" : "Odak";
            TimeText.Text = FormatTime(_session.GetRemaining(now));
            Motion.Set(this, RingProgressProperty, _session.GetProgress(now));
        }

        SetTimeFontSize();

        RingArea.Opacity = isPaused ? 0.5 : 1;

        // Hidden yeri korur, Collapsed yeri de bırakır.
        SessionPanel.Visibility = isSummary ? Visibility.Hidden : Visibility.Visible;
        SummaryPanel.Visibility = isSummary ? Visibility.Visible : Visibility.Hidden;
        ShowIf(LevelUpLine, _summary is { IsLevelUp: true });
        DurationPanel.Visibility = isReady ? Visibility.Visible : Visibility.Hidden;
        ShowIf(StartButton, isReady);
        ShowIf(PauseButton, isRunning);
        ShowIf(ResumeButton, isPaused);
        ShowIf(EndButton, _session != null);
        ShowIf(NextStepText, isReady);

        // Geçmiş ekranında çubuk hep durur, yoksa sayaca dönülecek bir yer kalmazdı.
        SetFocusMode(isRunning && TimerScreen.IsSelected);
        SetGlow(isStrong: isRunning || isSummary);

        // Seans çalışmıyorsa ekranda değişen bir şey yoktur, zamanlayıcı durur.
        _timer.IsEnabled = isRunning;
    }

    /// <summary>Açıkken halka, süre ve düğmeler dışındaki her şey solar.</summary>
    private void SetFocusMode(bool isOn)
    {
        // Bu metot saniyede 5 kez çağrılır, hareket yalnızca durum değişince başlar.
        if (_isFocusMode == isOn)
        {
            return;
        }

        _isFocusMode = isOn;
        Motion.FadeTo(_navigationBar, isVisible: !isOn, FadeMilliseconds);
        Motion.FadeTo(StatusPanel, isVisible: !isOn, FadeMilliseconds);
    }

    private void SetGlow(bool isStrong)
    {
        if (_isGlowStrong == isStrong)
        {
            return;
        }

        _isGlowStrong = isStrong;
        Motion.Animate(Glow, OpacityProperty, to: isStrong ? 1 : DimGlowOpacity, FadeMilliseconds);
    }

    private bool TryReadMinutes(out int minutes)
    {
        // NumberStyles.None yalnızca rakam kabul eder: "-5" ve "2,5" geçersizdir.
        bool isNumber = int.TryParse(
            MinutesBox.Text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out minutes);

        return isNumber && minutes >= MinMinutes && minutes <= MaxMinutes;
    }

    private void DrawGainedXp()
    {
        int xp = (int)Math.Round((double)GetValue(ShownXpProperty));
        GainedXpText.Text = xp == 0 ? "0 XP" : $"+{xp} XP";
    }

    private void DrawRing()
    {
        double progress = (double)GetValue(RingProgressProperty);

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
