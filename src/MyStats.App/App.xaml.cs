using System.IO;
using System.Windows;
using MyStats.Data;
using MyStats.Domain;

namespace MyStats.App;

/// <summary>Uygulamanın başlangıcı: veritabanını hazırlar, yarım kalan seansı okur, pencereyi açar.</summary>
public partial class App : Application
{
    // Geliştirirken yapılan denemeler gerçek seanslara karışmasın diye klasörler ayrıdır.
    // DEBUG, "dotnet run" ile tanımlıdır, yayınlanan .exe'de (Release) tanımlı değildir.
#if DEBUG
    private const string DataFolderName = "myStats-dev";
#else
    private const string DataFolderName = "myStats";
#endif

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // LocalApplicationData, Windows'ta %LOCALAPPDATA% klasörüdür.
        string databasePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            DataFolderName,
            "mystats.db");

        Database database = new(databasePath);
        FocusSessionRepository repository = new(database);
        FocusSession? activeSession;

        try
        {
            database.Prepare();
            activeSession = repository.GetActive();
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

        // Pencere, ihtiyacı olan nesneleri kendisi oluşturmaz, buradan alır (dependency injection).
        new MainWindow(repository, activeSession).Show();
    }
}
