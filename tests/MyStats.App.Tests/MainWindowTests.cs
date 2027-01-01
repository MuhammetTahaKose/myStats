using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using MyStats.Domain;

namespace MyStats.App.Tests;

/// <summary>
/// Pencerenin açılabildiğini dener. XAML'da adı yanlış yazılan bir kaynak derlemede değil, ancak pencere kurulurken hata verir.
/// </summary>
public class MainWindowTests
{
    [Fact]
    public void Window_LoadsEveryScreen() => Sta.Run(OpenScreens);

    private static void OpenScreens()
    {
        using TestApp app = new();

        // App sınıfı kullanılmaz: açılışında gerçek veritabanını hazırlar. Yalnızca onun stilleri yüklenir.
        Application application = new();
        application.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("pack://application:,,,/MyStats.App;component/Themes/Controls.xaml"),
        });

        MainWindow window = new(app.Main);
        TabControl screens = (TabControl)window.FindName("Screens");

        ShowEveryScreen(screens);

        // Gizli parçaların kalıpları kurulmaz. Kayıtlar varken grafikler ve listeler de görünür.
        app.WorkAndEnd(minutes: 25);
        app.AddTask("Ödev", TaskSize.Small);
        ShowEveryScreen(screens);

        Assert.Equal(5, screens.Items.Count);
        CheckDaySelection(screens, app.Main.Statistics);

        // Küçük sayacın kaynak adları da burada denenmiş olur.
        _ = new MiniTimerWindow(app.Timer, app.Main.SettingsStore, window);

        CheckToolTips(application);
    }

    private static void CheckDaySelection(TabControl screens, StatisticsViewModel statistics)
    {
        // Binding'lerin bir kısmı sırada bekler. Onlar işlenince ekran yeniden ölçülür.
        Show(screens, index: 2);
        WaitForBindings(screens);
        Show(screens, index: 2);

        // 1 Ocak perşembe, hem haritada hem grafikte. İkisi de basılınca aynı günü seçer.
        List<Button> today = FindDays(screens).Where(button => GetDay(button) == new DateOnly(2026, 1, 1)).ToList();
        Assert.Equal(2, today.Count);

        foreach (Button button in today)
        {
            Press(button);
            Assert.Equal(new DateOnly(2026, 1, 1), statistics.SelectedDay);
            Assert.All(FindDays(screens), day => Assert.Equal(today.Contains(day), Selector.GetIsSelected(day)));
            Assert.Equal(today.Single(day => day.DataContext is HeatDay), FindDays(screens).Single(HasDot));

            Press(button);
            Assert.Null(statistics.SelectedDay);
            Assert.DoesNotContain(FindDays(screens), Selector.GetIsSelected);
            Assert.DoesNotContain(FindDays(screens), HasDot);
        }

        // Cuma, cumartesi ve pazar henüz gelmedi: haritada 3, grafikte 3 kapalı gün.
        Assert.Equal(6, FindDays(screens).Count(day => !day.IsEnabled));
        Assert.All(FindDays(screens), day => Assert.Equal(GetDay(day) != null, day.IsEnabled));
    }

    // Fareyle tıklamanın ve Enter'ın yaptığı işi yapar.
    private static void Press(Button button)
    {
        ((IInvokeProvider)new ButtonAutomationPeer(button)).Invoke();
        WaitForBindings(button);
    }

    private static void WaitForBindings(DispatcherObject element) =>
        element.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);

    private static DateOnly? GetDay(Button button) => button.DataContext switch
    {
        HeatDay day => day.Day,
        ChartBar bar => bar.Day,
        _ => throw new ArgumentException("Bu düğme bir gün değil."),
    };

    // Nokta yalnızca haritanın karelerinde vardır, grafiğin sütunlarında bulunamaz.
    private static bool HasDot(Button day) =>
        day.Template.FindName("Dot", day) is UIElement { Visibility: Visibility.Visible };

    private static List<Button> FindDays(DependencyObject parent)
    {
        List<Button> days = [];

        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(parent, i);

            if (child is Button { DataContext: HeatDay or ChartBar } button)
            {
                days.Add(button);
            }

            days.AddRange(FindDays(child));
        }

        return days;
    }

    // Ayrı bir test değildir: bir süreçte yalnızca bir Application kurulabilir, ortak stiller de ondan okunur.
    private static void CheckToolTips(Application application)
    {
        // Stil adıyla istenmez. Yeni eklenen bir ipucu da koyu görünümü böyle alır.
        ToolTip shortTip = MeasureToolTip("Düzenle");
        ToolTip longTip = MeasureToolTip(string.Join(" ", Enumerable.Repeat("uzun ipucu", 20)));

        Assert.Same(application.FindResource("CardBrush"), shortTip.Background);
        Assert.Same(application.FindResource("TextBrush"), shortTip.Foreground);

        // Uzun metin genişlemek yerine alt satıra geçer.
        Assert.True(longTip.DesiredSize.Width <= longTip.MaxWidth);
        Assert.True(longTip.DesiredSize.Height > shortTip.DesiredSize.Height * 2);
    }

    private static ToolTip MeasureToolTip(string text)
    {
        ToolTip tip = new() { Content = text };
        tip.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return tip;
    }

    private static void ShowEveryScreen(TabControl screens)
    {
        for (int i = 0; i < screens.Items.Count; i++)
        {
            Show(screens, i);
        }
    }

    private static void Show(TabControl screens, int index)
    {
        screens.SelectedIndex = index;

        // Pencere gösterilmez. Ölçmek, ekrandaki bütün kalıpların (template) kurulmasına yeter.
        screens.Measure(new Size(1120, 720));
        screens.Arrange(new Rect(0, 0, 1120, 720));
    }
}
