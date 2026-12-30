using MyStats.Data;

namespace MyStats.App;

/// <summary>
/// Kayıtlardan okunmuş son XP. Seans da görev de XP yazar, ikisi de ardından burayı yeniler.
/// Seviyeyi gösteren ekran yalnızca burayı dinler.
/// </summary>
public class PlayerProgress(XpRepository repository) : ObservableObject
{
    public XpSnapshot Xp { get; private set => Set(ref field, value); } = repository.GetSnapshot();

    public void Reload() => Xp = repository.GetSnapshot();
}
