using System.Runtime.ExceptionServices;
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
    public void Window_LoadsEveryScreen()
    {
        // WPF öğeleri yalnızca STA türündeki bir iş parçacığında (thread) oluşturulabilir, xUnit'inkiler öyle değildir.
        Exception? error = null;
        Thread thread = new(() => error = Record.Exception(OpenScreens));
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        // Hatayı kendi satır numaralarıyla yeniden fırlatır.
        if (error != null)
        {
            ExceptionDispatchInfo.Throw(error);
        }
    }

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

        Assert.Equal(4, screens.Items.Count);

        // Küçük sayacın kaynak adları da burada denenmiş olur.
        _ = new MiniTimerWindow(app.Timer, window);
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
