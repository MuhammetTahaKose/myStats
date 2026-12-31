using MyStats.Domain;

namespace MyStats.App;

/// <summary>Görev listesinin bir satırı.</summary>
/// <remarks>
/// Görev değişince satır yenisiyle değiştirilmez, aynı satır güncellenir. Böylece klavye odağı satırda kalır.
/// </remarks>
public class TaskItem(UserTask task) : ObservableObject
{
    public UserTask Task
    {
        get;
        set
        {
            if (Set(ref field, value))
            {
                Notify(nameof(Title));
                Notify(nameof(SizeText));
                Notify(nameof(XpText));
                Notify(nameof(IsCompleted));
                Notify(nameof(ToggleName));
            }
        }
    } = task;

    public string Title => Task.Title;

    public string SizeText => TaskSizeText.FormatWithXp(Task.Size);

    public string XpText => $"{XpRules.GetTaskXp(Task.Size)} XP";

    public bool IsCompleted => Task.IsCompleted;

    /// <summary>Onay düğmesinin ekran okuyucudaki adı.</summary>
    public string ToggleName => IsCompleted ? $"Geri al: {Title}" : $"Tamamla: {Title}";

    /// <summary>Ekran okuyucular satırı bu metinle okur.</summary>
    public override string ToString() => Title;
}
