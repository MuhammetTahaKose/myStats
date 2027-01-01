using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using MyStats.Domain;

namespace MyStats.App;

/// <summary>
/// Ana pencere. Yalnızca görünümle ilgilenir: pencere boyutuna göre yerleşim ve hareketler.
/// Ne gösterileceğine ve düğmelerin ne yapacağına MainViewModel karar verir, XAML onu Binding ile okur.
/// </summary>
public partial class MainWindow : Window
{
    // Pencere bundan genişse geniş pano, darsa tek sütun görünür.
    private const double WideLayoutMinWidth = 840;

    // Dar ve bundan kısa pencerede halka küçülür, yoksa altındaki yazılar okunmayacak kadar küçülürdü.
    private const double ShortLayoutMaxHeight = 600;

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
    private readonly DispatcherTimer _refreshTimer = new() { Interval = TimeSpan.FromMilliseconds(200) };

    // Uygulama gece yarısından sonra açık kalırsa seri ve "bugün" bilgisi yenilensin diye.
    private readonly DispatcherTimer _dayTimer = new() { Interval = TimeSpan.FromSeconds(30) };

    private readonly MainViewModel _viewModel;
    private readonly TimerViewModel _timer;
    private readonly TasksViewModel _tasks;
    private readonly FrameworkElement _navigationBar;

    // Seans sürerken dikkat dağıtan parçalar gizlidir. null: ekran daha hiç çizilmedi.
    private bool? _isFocusMode;

    private bool? _isGlowStrong;

    // Özette en son gösterilen seviye. Görev tamamlanınca seviyenin değişip değişmediği buradan anlaşılır.
    private int _shownLevel;

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();

        // XAML'daki bütün Binding'ler bu nesneden başlar.
        DataContext = viewModel;
        _viewModel = viewModel;
        _timer = viewModel.Timer;
        _tasks = viewModel.Tasks;

        // Küçük ekranda pencere görünen alandan taşmasın.
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        ApplyLayout(new Size(Width, Height));

        // Çubuk stilin içinde tanımlıdır, stil uygulanmadan bulunamaz.
        Screens.ApplyTemplate();
        _navigationBar = (FrameworkElement)Screens.Template.FindName("NavigationBar", Screens);

        _timer.PropertyChanged += Timer_PropertyChanged;
        _timer.SessionFinished += _ => PlaySummary(_timer.Summary!, isNew: true);
        _tasks.PropertyChanged += Tasks_PropertyChanged;
        _tasks.Items.CollectionChanged += Tasks_CollectionChanged;
        viewModel.Statistics.PropertyChanged += Statistics_PropertyChanged;

        // Sonuç yazısı kartın en altındadır, ekranın dışında kalabilir. Loaded: yazı yerleştikten sonra kaydırılır.
        viewModel.Backup.PropertyChanged += (_, _) =>
            Dispatcher.InvokeAsync(BackupCard.BringIntoView, DispatcherPriority.Loaded);

        _refreshTimer.Tick += (_, _) => _timer.Tick();
        _dayTimer.Tick += (_, _) => _timer.CheckDay();
        _dayTimer.Start();

        Motion.Set(this, RingProgressProperty, _timer.RingProgress);
        ShowState();

        // Süresi uygulama kapalıyken dolan seans burada biter. Pencere artık dinlediği için özeti de görünür.
        _timer.Tick();
    }

    /// <summary>Yedek geri yüklenince eski pencerenin yerine, aynı yerde ve aynı ekranda açılır.</summary>
    public void TakePlaceOf(MainWindow old)
    {
        Rect place = old.RestoreBounds;
        WindowStartupLocation = WindowStartupLocation.Manual;
        (Left, Top, Width, Height) = (place.Left, place.Top, place.Width, place.Height);
        WindowState = old.WindowState;
        SettingsScreen.IsSelected = true;
    }

    // Çalışan bir DispatcherTimer, kapanan pencereyi ve onun eski kayıtlarını bellekte tutardı.
    protected override void OnClosed(EventArgs e)
    {
        _refreshTimer.Stop();
        _dayTimer.Stop();
        base.OnClosed(e);
    }

    /// <summary>Pencereyi gösterir ve öne getirir, küçültülmüşse geri açar.</summary>
    public void BringToFront()
    {
        Show();

        if (WindowState == WindowState.Minimized)
        {
            // Normal yapmak yetmezdi: ekranı kaplayan pencere eski boyutuna dönmeli.
            SystemCommands.RestoreWindow(this);
        }

        Activate();
    }

    private void Window_SizeChanged(object sender, SizeChangedEventArgs e) => ApplyLayout(e.NewSize);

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

        if (TasksScreen.IsSelected)
        {
            _tasks.Reload();
        }
        else if (StatisticsScreen.IsSelected)
        {
            _viewModel.Statistics.Reload();
        }
        else if (HistoryScreen.IsSelected)
        {
            _viewModel.ReloadHistory();
        }
        else if (SettingsScreen.IsSelected)
        {
            _viewModel.Settings.Reload();
        }

        ShowState();
    }

    // Hafta değişince çubuklar yeniden kurulur. Basılan çubukla birlikte klavye odağı da kaybolurdu, ekrana geri verilir.
    // Background: WPF, kaldırılan çubuğun odağını Loaded'dan sonra geri alır. Daha erken bakılsaydı odak yerinde sanılırdı.
    private void Statistics_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(StatisticsViewModel.SelectedDay) && StatisticsScroller.IsKeyboardFocusWithin)
        {
            Dispatcher.InvokeAsync(
                () =>
                {
                    if (!StatisticsScroller.IsKeyboardFocusWithin)
                    {
                        StatisticsScroller.Focus();
                    }
                },
                DispatcherPriority.Background);
        }
    }

    // Günler ve tuşlar tıklamayı kendileri karşılar (Handled), buraya yalnızca boşluğa yapılan tıklama ulaşır.
    private void Statistics_MouseLeftButtonUp(object sender, MouseButtonEventArgs e) =>
        _viewModel.Statistics.ClearSelectionCommand.Execute(null);

    // Kalem düğmesine basınca düzenlenecek yazı hazır beklesin.
    private void Tasks_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TasksViewModel.IsEditing) && _tasks.IsEditing)
        {
            FocusText(TaskTitleBox);
        }
    }

    // Silinen satırla birlikte klavye odağı da kaybolurdu, forma geri verilir.
    private void Tasks_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Remove)
        {
            FocusText(TaskTitleBox);
        }
    }

    // BeginInvoke: şu anki tıklama bitip form dolduktan sonra çalışır.
    private void FocusText(TextBox box) => Dispatcher.BeginInvoke(() =>
    {
        box.Focus();
        box.SelectAll();
    });

    private void Timer_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(TimerViewModel.State):
                KeepFocusInTimer();
                ShowState();
                break;

            // Özel seçilince dakika hemen yazılabilsin.
            case nameof(TimerViewModel.IsCustomDuration) when _timer.IsCustomDuration:
                FocusText(MinutesBox);
                break;

            // Özet açıkken görev tamamlandı veya geri alındı.
            case nameof(TimerViewModel.Summary) when _timer is { IsSummary: true, Summary: { } summary }:
                PlaySummary(summary, isNew: false);
                break;

            // Özette halkayı PlaySummary doldurur, burada dokunulmaz.
            case nameof(TimerViewModel.RingProgress) when !_timer.IsSummary:
                Motion.Set(this, RingProgressProperty, _timer.RingProgress);
                break;
        }
    }

    // Basılan düğme durum değişince gizlenir (Başlat, yerini Duraklat'a bırakır) ve klavye odağı boşta kalırdı.
    // Odak o sırada görünen ilk düğmeye geçer. Loaded: yeni düğmeler yerleştikten sonra.
    private void KeepFocusInTimer()
    {
        if (Keyboard.FocusedElement is Button button && button.IsDescendantOf(TimerColumn))
        {
            Dispatcher.InvokeAsync(
                () => (_timer.IsSummary ? SummaryButtons : TimerButtons).MoveFocus(new TraversalRequest(FocusNavigationDirection.First)),
                DispatcherPriority.Loaded);
        }
    }

    /// <summary>Halkayı ve yazıları pencere boyutuna göre boyutlandırır. Seansa dokunmaz.</summary>
    private void ApplyLayout(Size window)
    {
        bool isWide = window.Width >= WideLayoutMinWidth;
        double ringSize = isWide ? 300 : window.Height >= ShortLayoutMaxHeight ? 240 : 180;

        RingArea.Width = ringSize;
        RingArea.Height = ringSize;
        SetTimeFontSize();

        // Durum yazısı ("Odak") sürenin altında durur, halka küçülünce ona yaklaşır.
        StatusLine.Margin = new Thickness(0, ringSize / 3 + 16, 0, 0);

        // Dar pencerede sütun küçültüldüğü için cümle bir boy büyük yazılır.
        NextStepText.FontSize = isWide ? 13 : 15;

        // Genişken seviye köşede durur ve halka bütün alanın ortasındadır, darken seviye halkanın üstünde yer kaplar.
        TodayCorner.Visibility = isWide ? Visibility.Visible : Visibility.Collapsed;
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

        StatisticsNumbers.Columns = isWide ? 3 : 1;
        StatisticsCharts.Columns = isWide ? 2 : 1;
        DockPanel.SetDock(HeatmapText, isWide ? Dock.Left : Dock.Top);
        HeatmapText.Width = isWide ? 210 : double.NaN;

        // Darken yazıların üstünde "Genel görünüm" tuşuna hep yer ayrılır. Genişken yazılar ortadadır, yer zaten vardır.
        HeatmapText.Margin = isWide ? new Thickness(0, 0, 20, 0) : new Thickness(0, 34, 0, 14);

        // Çubuğun çevresine ve pencerenin kenarlarına 44 birim kalır. 92 birim, geniş pencerede yeterli.
        Resources["ScreenTabWidth"] = Math.Min(92, (window.Width - 44) / Screens.Items.Count);

        DrawRing();
    }

    // Özetteki "1 sa 28 dk" yazısı "25:00"dan uzundur, halkaya sığması için küçülür.
    private void SetTimeFontSize() => TimeText.FontSize = RingArea.Width * (_timer?.IsSummary == true ? 0.16 : 0.245);

    /// <summary>Durum veya ekran değişince görünümü ona uydurur.</summary>
    private void ShowState()
    {
        SetTimeFontSize();

        // Geçmiş ekranında çubuk hep durur, yoksa sayaca dönülecek bir yer kalmazdı.
        SetFocusMode(_timer.IsRunning && TimerScreen.IsSelected);
        SetGlow(isStrong: _timer.IsRunning || _timer.IsSummary);

        if (!_timer.IsSummary)
        {
            Motion.Set(NewXpBar, RangeBase.ValueProperty, 0.0);
        }

        // Seans veya mola sürmüyorsa ekranda değişen bir şey yoktur, zamanlayıcı durur.
        _refreshTimer.IsEnabled = _timer.IsRunning || _timer.IsOnBreak;
    }

    /// <summary>Özetin hareketlerini başlatır. Animasyonlar kapalıysa son durum doğrudan görünür.</summary>
    /// <param name="isNew">false: özet zaten açıktı, sayılar sıfırdan değil bulundukları yerden devam eder.</param>
    private void PlaySummary(SessionSummary summary, bool isNew)
    {
        int oldLevel = isNew ? summary.Before.Level : _shownLevel;
        _shownLevel = summary.After.Level;

        Motion.Animate(this, RingProgressProperty, to: 1, FadeMilliseconds);
        Motion.Animate(this, ShownXpProperty, to: summary.GainedXp, RewardMilliseconds, from: isNew ? 0 : null);
        Motion.Animate(
            NewXpBar, RangeBase.ValueProperty, to: summary.After.Ratio, RewardMilliseconds,
            from: isNew || _shownLevel != oldLevel ? summary.OldRatio : null);

        // Önceki özetin sayısı aynıysa değer değişmez ve yazı kendiliğinden yenilenmez.
        DrawGainedXp();

        if (_shownLevel > oldLevel && Motion.IsEnabled)
        {
            ((Storyboard)Resources["LevelUpWave"]).Begin(this);
        }
    }

    /// <summary>Açıkken halka, süre ve düğmeler dışındaki her şey solar.</summary>
    private void SetFocusMode(bool isOn)
    {
        // Hareket yalnızca durum değişince başlar.
        if (_isFocusMode == isOn)
        {
            return;
        }

        _isFocusMode = isOn;
        Motion.FadeTo(_navigationBar, isVisible: !isOn, FadeMilliseconds);
        Motion.FadeTo(StatusPanel, isVisible: !isOn, FadeMilliseconds);
        Motion.FadeTo(TodayPanel, isVisible: !isOn, FadeMilliseconds);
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
}
