using System.Windows;
using System.Windows.Controls;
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

        // Küçük sayacın kaynak adları da burada denenmiş olur.
        _ = new MiniTimerWindow(app.Timer, app.Main.SettingsStore, window);

        CheckToolTips(application);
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
            screens.SelectedIndex = i;

            // Pencere gösterilmez. Ölçmek, ekrandaki bütün kalıpların (template) kurulmasına yeter.
            screens.Measure(new Size(1120, 720));
            screens.Arrange(new Rect(0, 0, 1120, 720));
        }
    }
}
