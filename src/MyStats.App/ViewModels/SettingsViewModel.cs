using System.Globalization;
using System.IO;
using System.Security;
using MyStats.Domain;

namespace MyStats.App;

/// <summary>Ayarlar ekranının mantığı. Kaydet düğmesi yoktur, her değişiklik hemen kaydedilir ve geçerli olur.</summary>
public class SettingsViewModel : ObservableObject
{
    private readonly SettingsStore _store;
    private readonly SaveGuard _guard;
    private readonly IDialogs _dialogs;
    private readonly IAutoStart _autoStart;

    public SettingsViewModel(SettingsStore store, SaveGuard guard, IDialogs dialogs, IAutoStart autoStart)
    {
        _store = store;
        _guard = guard;
        _dialogs = dialogs;
        _autoStart = autoStart;
        GoalText = SavedGoalText;
    }

    /// <summary>Günlük hedef kutusundaki metin. Yalnızca geçerli sayı kaydedilir, geçersizken eski hedef sürer.</summary>
    public string GoalText
    {
        get;
        set
        {
            if (!Set(ref field, value))
            {
                return;
            }

            bool isNumber = int.TryParse(value.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int minutes);
            bool isValid = isNumber && Settings.IsValidDailyGoal(minutes);

            GoalErrorText = isValid
                ? ""
                : $"{Settings.MinDailyGoalMinutes} ile {Settings.MaxDailyGoalMinutes} arasında bir tam sayı yazın. " +
                  $"Şu anki hedef {SavedGoalText} dakika.";

            if (isValid && minutes != _store.Current.DailyGoalMinutes)
            {
                Change(_store.Current with { DailyGoalMinutes = minutes }, nameof(GoalText));
            }
        }
    }

    public string GoalErrorText { get; private set => Set(ref field, value); } = "";

    public bool ShowNotifications
    {
        get => _store.Current.ShowNotifications;
        set => Change(_store.Current with { ShowNotifications = value }, nameof(ShowNotifications));
    }

    public bool ShowMiniTimer
    {
        get => _store.Current.ShowMiniTimer;
        set => Change(_store.Current with { ShowMiniTimer = value }, nameof(ShowMiniTimer));
    }

    public bool UseShortcut
    {
        get => _store.Current.UseShortcut;
        set => Change(_store.Current with { UseShortcut = value }, nameof(UseShortcut));
    }

    /// <summary>
    /// Bu tercih veritabanında durmaz, Windows'un başlangıç listesinden okunur.
    /// İki yerde dursaydı liste dışarıdan değişince ekran yanlış bilgi verirdi.
    /// </summary>
    public bool StartWithWindows
    {
        get => _autoStart.IsEnabled;
        set
        {
            try
            {
                _autoStart.Set(value);
            }
            catch (Exception error) when (error is UnauthorizedAccessException or SecurityException or IOException)
            {
                _dialogs.ShowError($"Windows'un başlangıç listesi değiştirilemedi.\n\nNeden: {error.Message}");
            }

            Notify(nameof(StartWithWindows));
        }
    }

    /// <summary>Seçili mola dakikası. 0, çalışılan süreye göre önerilen molayı anlatır.</summary>
    public int BreakMinutes
    {
        get => _store.Current.BreakMinutes ?? 0;
        set => Change(_store.Current with { BreakMinutes = value == 0 ? null : value }, nameof(BreakMinutes));
    }

    /// <summary>Kısayol açık olduğu halde çalışmıyorsa nedeni, çalışıyorsa boş. Uygulama, kısayolu kaydettirince yazar.</summary>
    public string ShortcutNote { get; set => Set(ref field, value); } = "";

    private string SavedGoalText => _store.Current.DailyGoalMinutes.ToString(CultureInfo.InvariantCulture);

    /// <summary>Ekran açılınca yarım bırakılmış bir yazı yerine geçerli hedef görünür.</summary>
    public void Reload()
    {
        GoalText = SavedGoalText;
        Notify(nameof(StartWithWindows));
    }

    private void Change(Settings settings, string name)
    {
        _guard.Try(() => _store.Change(settings));

        // Kaydedilemediyse de haber verilir: ekrandaki düğme eski yerine dönmeli.
        Notify(name);
    }
}
