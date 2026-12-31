using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Input;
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
    private TrayIcon? _trayIcon;
    private GlobalShortcut? _shortcut;
    private MainWindow? _window;
    private MiniTimerWindow? _miniTimer;

    // Çıkarken veya Windows kapanırken pencere tepsiye saklanmaz.
    private bool _isExiting;
    private bool _isTrayExplained;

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

        if (OpenRecords() is not { } viewModel)
        {
            return;
        }

        CreateWindow(viewModel);

        // Windows ile birlikte başladıysa pencere açılmaz, uygulama tepside bekler.
        if (!e.Args.Contains(AutoStart.TrayArgument))
        {
            _window!.Show();
        }

        _instance.WhenAskedToShow(() => Dispatcher.BeginInvoke(() => _window!.BringToFront()));
    }

    /// <summary>Veritabanını hazırlar ve view model'leri kurar. Açılamazsa nedenini söyler, uygulamayı kapatır ve null döner.</summary>
    private MainViewModel? OpenRecords()
    {
        // LocalApplicationData, Windows'ta %LOCALAPPDATA% klasörüdür.
        string databasePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            DataFolderName,
            "mystats.db");

        // Bilgisayarın saati. Testler view model'lere bunun yerine sahte bir saat verir.
        TimeProvider clock = TimeProvider.System;

        try
        {
            Database database = new(databasePath);
            database.Prepare();

            // v0.2.0 ile biten seansların XP'si yoktur, burada bir kez tamamlanır.
            new SessionFinisher(database, clock.LocalTimeZone).AwardMissing(clock.GetUtcNow());
            return new MainViewModel(
                database, clock, new MessageBoxDialogs(), new AutoStart(DataFolderName, Environment.ProcessPath!));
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
            return null;
        }
    }

    /// <summary>Pencereyi, tepsi simgesini ve küçük sayacı verilen kayıtlara bağlar.</summary>
    private void CreateWindow(MainViewModel viewModel)
    {
        // Pencere, ihtiyacı olan nesneyi kendisi oluşturmaz, buradan alır (dependency injection).
        MainWindow window = new(viewModel);

        _window = window;

        // Pencere saklanınca uygulama çalışır, kapanınca biter.
        MainWindow = window;
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        _trayIcon = new TrayIcon(
            viewModel.Timer, open: window.BringToFront, toggle: () => ToggleSession(viewModel.Timer, window), exit: Quit);
        // Pencere öndeyse sonuç zaten ekrandadır.
        viewModel.Timer.TimeUp += notice =>
        {
            if (!window.IsActive && viewModel.SettingsStore.Current.ShowNotifications)
            {
                _trayIcon.ShowMessage(notice.Title, notice.Text);
            }
        };
        window.Closing += (_, e) => KeepInTray(viewModel.Timer, window, e);
        viewModel.Backup.Restored += ShowRestoredRecords;

        UpdateShortcut(viewModel, window);
        viewModel.SettingsStore.PropertyChanged += (_, _) => UpdateShortcut(viewModel, window);

        // Kendi görünme koşulunu kendisi izler.
        _miniTimer = new MiniTimerWindow(viewModel.Timer, viewModel.SettingsStore, window);
    }

    // Eski pencere, sayaç ve listeler önceki kayıtları tutar. Tek tek yenilemek yerine hepsi baştan kurulur.
    private void ShowRestoredRecords()
    {
        MainWindow old = _window!;
        MiniTimerWindow oldMiniTimer = _miniTimer!;

        if (OpenRecords() is not { } viewModel)
        {
            return;
        }

        _trayIcon!.Dispose();
        _shortcut?.Dispose();
        _shortcut = null;

        CreateWindow(viewModel);
        _window!.TakePlaceOf(old);
        viewModel.Backup.ResultText = "Yedek geri yüklendi. Önceki kayıtların kopyası \"yedekler\" klasöründe.";
        _window.Show();
        oldMiniTimer.Close();
        old.Close();
    }

    // Seans sürerken pencereyi kapatmak seansı bitirmez, uygulama tepside kalır.
    private void KeepInTray(TimerViewModel timer, MainWindow window, CancelEventArgs e)
    {
        if (_isExiting || !timer.IsActive)
        {
            return;
        }

        e.Cancel = true;
        window.Hide();

        // Her kapatışta değil, uygulama her açıldığında bir kez anlatılır.
        if (!_isTrayExplained)
        {
            _isTrayExplained = true;
            _trayIcon!.ShowMessage("myStats arka planda çalışıyor", "Açmak veya kapatmak için saatin yanındaki simgeyi kullan.");
        }
    }

    /// <summary>Kısayolu ayara uydurur. Kapalıysa tuşlar başka programlara kalır.</summary>
    private void UpdateShortcut(MainViewModel viewModel, MainWindow window)
    {
        bool isWanted = viewModel.SettingsStore.Current.UseShortcut;

        if (isWanted == (_shortcut != null))
        {
            return;
        }

        _shortcut?.Dispose();

        // Ctrl+Alt ile harf seçilmedi: Türkçe klavyede AltGr aynı birleşimdir ve @, # gibi işaretleri yazar.
        _shortcut = isWanted
            ? new GlobalShortcut(ModifierKeys.Control | ModifierKeys.Alt, Key.F9, () => ToggleSession(viewModel.Timer, window))
            : null;

        _trayIcon!.ShowShortcut(_shortcut is { IsRegistered: true } ? "Ctrl+Alt+F9" : "");
        viewModel.Settings.ShortcutNote = _shortcut is { IsRegistered: false }
            ? "Bu kısayolu şu anda başka bir program kullanıyor."
            : "";
    }

    private static void ToggleSession(TimerViewModel timer, MainWindow window)
    {
        timer.ToggleCommand.Execute(null);

        // Süre yanlış yazılmışsa seans başlamaz, neden başlamadığı pencerede yazar.
        if (timer.ErrorText != "")
        {
            window.BringToFront();
        }
    }

    private void Quit()
    {
        _isExiting = true;
        Shutdown();
    }

    /// <summary>Oturum kapanıyor veya bilgisayar yeniden başlıyor.</summary>
    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        _isExiting = true;
        base.OnSessionEnding(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _shortcut?.Dispose();
        _trayIcon?.Dispose();
        _instance?.Dispose();
        base.OnExit(e);
    }
}
