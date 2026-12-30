using MyStats.Data;
using MyStats.Domain;

namespace MyStats.App;

/// <summary>
/// Geçerli ayarların tek yeri (single source of truth). Sayaç, pano ve pencereler ayarı buradan okur, yalnızca Ayarlar ekranı değiştirir.
/// </summary>
public class SettingsStore(SettingsRepository repository, TimeProvider clock) : ObservableObject
{
    public Settings Current { get; private set => Set(ref field, value); } = repository.Get();

    /// <summary>Önce kaydeder. Kaydedilemezse hata çıkar ve eski ayarlar geçerli kalır.</summary>
    public void Change(Settings settings)
    {
        repository.Save(settings, clock.GetUtcNow());
        Current = settings;
    }
}
