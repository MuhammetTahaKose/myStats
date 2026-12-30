using System.IO;
using Microsoft.Data.Sqlite;
using MyStats.Data;

namespace MyStats.App;

/// <summary>Ayarlar ekranındaki yedek alma ve geri yükleme düğmeleri.</summary>
public class BackupViewModel : ObservableObject
{
    private readonly Database _database;
    private readonly TimerViewModel _timer;
    private readonly IDialogs _dialogs;
    private readonly TimeProvider _clock;

    public BackupViewModel(Database database, TimerViewModel timer, IDialogs dialogs, TimeProvider clock)
    {
        _database = database;
        _timer = timer;
        _dialogs = dialogs;
        _clock = clock;
        BackUpCommand = new RelayCommand(BackUp);
        RestoreCommand = new RelayCommand(Restore);
    }

    public RelayCommand BackUpCommand { get; }

    public RelayCommand RestoreCommand { get; }

    /// <summary>Son işlemin sonucu.</summary>
    public string ResultText { get; set => Set(ref field, value); } = "";

    /// <summary>
    /// Kayıtlar değişti. Açık view model'ler eski kayıtları gösterir, uygulama hepsini yeniden kurmalıdır.
    /// </summary>
    public event Action? Restored;

    private DateTime LocalNow => TimeZoneInfo.ConvertTime(_clock.GetUtcNow(), _clock.LocalTimeZone).DateTime;

    private void BackUp()
    {
        // Süren seansın bitişi yedekte olmazdı. Geri yüklenince uygulama onu süresi dolmuş sayardı.
        if (IsBlockedByTimer() ||
            _dialogs.ChooseBackupTarget($"myStats-yedek-{LocalNow:yyyy-MM-dd}.db") is not { } path ||
            IsBlockedByTimer())
        {
            return;
        }

        if (Try("Yedek alınamadı.", () => _database.BackUp(path)))
        {
            ResultText = $"Yedek alındı: {Path.GetFileName(path)}";
        }
    }

    private void Restore()
    {
        if (IsBlockedByTimer() || _dialogs.ChooseBackup() is not { } path)
        {
            return;
        }

        bool isConfirmed = _dialogs.Confirm(
            $"\"{Path.GetFileName(path)}\" yedeğine dönülsün mü?\n\n" +
            "Şimdiki seansların, görevlerin, XP'lerin ve ayarların yerine yedektekiler gelir. " +
            "Şimdiki kayıtların bir kopyası önce \"yedekler\" klasörüne alınır.");

        // Pencereler açıkken klavye kısayolu yeni bir seans başlatmış olabilir.
        if (!isConfirmed || IsBlockedByTimer())
        {
            return;
        }

        if (Try("Yedek geri yüklenemedi. Şimdiki kayıtların değişmedi.", () => _database.Restore(path, LocalNow)))
        {
            Restored?.Invoke();
        }
    }

    private bool IsBlockedByTimer()
    {
        if (_timer.IsActive)
        {
            _dialogs.ShowError("Yedek işlemleri için önce süren seansı veya molayı bitir.");
        }

        return _timer.IsActive;
    }

    private bool Try(string failure, Action action)
    {
        try
        {
            action();
            return true;
        }
        catch (Exception error) when (
            error is IOException or UnauthorizedAccessException or SqliteException
                or InvalidBackupException or DatabaseTooNewException)
        {
            ResultText = "";
            _dialogs.ShowError($"{failure}\n\nNeden: {error.Message}");
            return false;
        }
    }
}
