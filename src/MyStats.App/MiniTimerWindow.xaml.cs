using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Screen = System.Windows.Forms.Screen;

namespace MyStats.App;

/// <summary>
/// Ekranda her şeyin üstünde duran küçük sayaç. Seans varken ve ana pencere önde değilken görünür.
/// </summary>
public partial class MiniTimerWindow : Window
{
    private const double TopGap = 12;

    private readonly TimerViewModel _timer;
    private readonly SettingsStore _settings;
    private readonly MainWindow _main;

    // Kullanıcının bıraktığı yer. Pencere üstüne gelince genişler ve ekran kenarında içeri kayar,
    // daralınca buraya döner. null: daha hiç gösterilmedi.
    private Point? _place;

    // Sürüklerken farenin pencere içindeki yeri.
    private Point _grabbedAt;

    public MiniTimerWindow(TimerViewModel timer, SettingsStore settings, MainWindow main)
    {
        InitializeComponent();
        DataContext = timer;
        _timer = timer;
        _settings = settings;
        _main = main;

        main.Activated += (_, _) => ShowOrHide();
        main.Deactivated += (_, _) => ShowOrHide();
        timer.PropertyChanged += Timer_PropertyChanged;
        settings.PropertyChanged += (_, _) => ShowOrHide();
        SizeChanged += (_, _) => PutOnScreen();
        Pill.MouseLeftButtonDown += Pill_MouseLeftButtonDown;
        Pill.MouseMove += Pill_MouseMove;
        Pill.MouseLeftButtonUp += (_, _) => Pill.ReleaseMouseCapture();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        // NoActivate: tıklanınca öne geçmez. ToolWindow: Alt+Tab listesinde görünmez.
        nint handle = new WindowInteropHelper(this).Handle;
        nint style = NativeMethods.GetWindowLongPtr(handle, NativeMethods.ExtendedStyle);
        NativeMethods.SetWindowLongPtr(
            handle, NativeMethods.ExtendedStyle, style | NativeMethods.NoActivate | NativeMethods.ToolWindow);
    }

    private void Timer_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TimerViewModel.State))
        {
            ShowOrHide();
        }
    }

    private void ShowOrHide()
    {
        if (_main.IsActive || !_settings.Current.ShowMiniTimer || !(_timer.IsRunning || _timer.IsPaused))
        {
            Hide();
            return;
        }

        Show();
        PutOnScreen();
    }

    private void Pill_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            _main.BringToFront();
            return;
        }

        _grabbedAt = e.GetPosition(this);
        Pill.CaptureMouse();
    }

    // DragMove kullanılmaz: odak almayan pencerede hareket, fare bırakılana kadar görünmez.
    private void Pill_MouseMove(object sender, MouseEventArgs e)
    {
        if (!Pill.IsMouseCaptured)
        {
            return;
        }

        Vector moved = e.GetPosition(this) - _grabbedAt;
        _place = new Point(Left + moved.X, Top + moved.Y);
        PutOnScreen();
    }

    /// <summary>Pencereyi yerine koyar. O yer ekranın dışında kalıyorsa içeri çeker.</summary>
    private void PutOnScreen()
    {
        if (!IsVisible || ActualWidth == 0)
        {
            return;
        }

        // Windows ekranı piksel ile, WPF kendi birimiyle ölçer. %125 ölçekte bir birim 1,25 pikseldir.
        DpiScale scale = VisualTreeHelper.GetDpi(this);
        Point place = _place ?? new Point(0, 0);
        System.Drawing.Rectangle pixels = _place == null
            ? Screen.PrimaryScreen!.WorkingArea
            : Screen.FromPoint(new System.Drawing.Point(
                (int)((place.X + ActualWidth / 2) * scale.DpiScaleX), (int)((place.Y + ActualHeight / 2) * scale.DpiScaleY)))
                .WorkingArea;
        Rect area = new(
            pixels.X / scale.DpiScaleX, pixels.Y / scale.DpiScaleY,
            pixels.Width / scale.DpiScaleX, pixels.Height / scale.DpiScaleY);

        // İlk yeri ekranın üst ortasıdır.
        _place ??= new Point(area.X + (area.Width - ActualWidth) / 2, area.Y + TopGap);

        Point inside = KeepInside(_place.Value, new Size(ActualWidth, ActualHeight), area);
        Left = inside.X;
        Top = inside.Y;
    }

    /// <summary>Verilen boyuttaki pencerenin alandan taşmadığı en yakın yer.</summary>
    public static Point KeepInside(Point place, Size size, Rect area) => new(
        Math.Clamp(place.X, area.Left, Math.Max(area.Left, area.Right - size.Width)),
        Math.Clamp(place.Y, area.Top, Math.Max(area.Top, area.Bottom - size.Height)));
}
