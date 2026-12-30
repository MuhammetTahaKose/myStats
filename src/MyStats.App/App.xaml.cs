using System.IO;
using System.Windows;
using MyStats.Data;
using MyStats.Domain;

namespace MyStats.App;

/// <summary>Uygulamanın başlangıcı: veritabanını hazırlar, kayıtlı seansları okur, pencereyi açar.</summary>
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
        XpRepository xpRepository = new(database);
        SessionFinisher finisher = new(database, TimeZoneInfo.Local);
        FocusSession? activeSession;
        IReadOnlyList<FocusSession> finishedSessions;
        XpSnapshot xp;

        try
        {
            database.Prepare();

            // v0.2.0 ile biten seansların XP'si yoktur, burada bir kez tamamlanır.
            finisher.AwardMissing(DateTimeOffset.UtcNow);
            activeSession = repository.GetActive();
            finishedSessions = repository.GetFinished();
            xp = xpRepository.GetSnapshot();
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
        new MainWindow(repository, finisher, xpRepository, activeSession, finishedSessions, xp).Show();
    }
}
