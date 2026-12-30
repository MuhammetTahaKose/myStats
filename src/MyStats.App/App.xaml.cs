using System.IO;
using System.Windows;
using MyStats.Data;

namespace MyStats.App;

/// <summary>Uygulamanın başlangıcı: önce veritabanını hazırlar, sonra pencereyi açar.</summary>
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

        try
        {
            new Database(databasePath).Prepare();
        }
        catch (Exception error)
        {
            // Neden ne olursa olsun veritabanı olmadan devam edilmez: seanslar sessizce kaybolurdu.
            MessageBox.Show(
                $"Veritabanı açılamadı.\n\n{error.Message}\n\nDosya: {databasePath}",
                "myStats",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
            return;
        }

        new MainWindow().Show();
    }
}
