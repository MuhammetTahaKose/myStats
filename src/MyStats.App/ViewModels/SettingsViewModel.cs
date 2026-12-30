using MyStats.Domain;

namespace MyStats.App;

/// <summary>Ayarlar ekranının mantığı. Kaydet düğmesi yoktur, her değişiklik hemen kaydedilir ve geçerli olur.</summary>
public class SettingsViewModel : ObservableObject
{
    private readonly SettingsStore _store;
    private readonly SaveGuard _guard;

    public SettingsViewModel(SettingsStore store, SaveGuard guard)
    {
        _store = store;
        _guard = guard;
    }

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

    /// <summary>Seçili mola dakikası. 0, çalışılan süreye göre önerilen molayı anlatır.</summary>
    public int BreakMinutes
    {
        get => _store.Current.BreakMinutes ?? 0;
        set => Change(_store.Current with { BreakMinutes = value == 0 ? null : value }, nameof(BreakMinutes));
    }

    /// <summary>Kısayol açık olduğu halde çalışmıyorsa nedeni, çalışıyorsa boş. Uygulama, kısayolu kaydettirince yazar.</summary>
    public string ShortcutNote { get; set => Set(ref field, value); } = "";

    private void Change(Settings settings, string name)
    {
        _guard.Try(() => _store.Change(settings));

        // Kaydedilemediyse de haber verilir: ekrandaki düğme eski yerine dönmeli.
        Notify(name);
    }
}
