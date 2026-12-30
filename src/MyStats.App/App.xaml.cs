using System.IO;
using System.Windows;
using MyStats.Data;

namespace MyStats.App;

/// <summary>Uygulamanın başlangıcı: veritabanını hazırlar, view model'leri kurar, pencereyi açar.</summary>
public partial class App : Application
{
    // Geliştirirken yapılan denemeler gerçek seanslara karışmasın diye klasörler ayrıdır.
    // DEBUG, "dotnet run" ile tanımlıdır, yayınlanan .exe'de (Release) tanımlı değildir.
#if DEBUG
    private const string DataFolderName = "myStats-dev";
#else
    private const string DataFolderName = "myStats";
#endif

    private SingleInstance? _instance;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // İki pencere aynı seansı ayrı ayrı yönetirdi. İkinci açılış bu yüzden veritabanına hiç dokunmaz.
        _instance = new SingleInstance(DataFolderName);

        if (!_instance.IsFirst)
        {
            _instance.AskFirstToShow();
            Shutdown();
            return;
        }

        // LocalApplicationData, Windows'ta %LOCALAPPDATA% klasörüdür.
        string databasePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            DataFolderName,
            "mystats.db");

        // Bilgisayarın saati. Testler view model'lere bunun yerine sahte bir saat verir.
        TimeProvider clock = TimeProvider.System;
        MainViewModel viewModel;

        try
        {
            Database database = new(databasePath);
            database.Prepare();

            // v0.2.0 ile biten seansların XP'si yoktur, burada bir kez tamamlanır.
            new SessionFinisher(database, clock.LocalTimeZone).AwardMissing(clock.GetUtcNow());
            viewModel = new MainViewModel(database, clock, new MessageBoxDialogs());
        }
        catch (Exception error)
        {
            // Neden ne olursa olsun veritabanı olmadan devam edilmez: seanslar sessizce kaybolurdu.
            MessageBox.Show(
                "Seans kayıtları okunamadığı için myStats açılamadı.\n\n" +
                $"Neden: {error.Message}\n\n" +
                $"Uygulama kayıt dosyasını silmedi. Dosyanın yeri:\n{databasePath}",
                "myStats",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
            return;
        }

        // Pencere, ihtiyacı olan nesneyi kendisi oluşturmaz, buradan alır (dependency injection).
        MainWindow window = new(viewModel);
        window.Show();

        _instance.WhenAskedToShow(() => Dispatcher.BeginInvoke(window.BringToFront));
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _instance?.Dispose();
        base.OnExit(e);
    }
}
