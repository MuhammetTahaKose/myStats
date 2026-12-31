using MyStats.Domain;

namespace MyStats.App;

/// <summary>Sayaçtaki görev seçicinin bir satırı.</summary>
/// <remarks>
/// record olduğu için aynı görevin iki satırı eşittir: liste yeniden okununca seçim kaybolmaz.
/// </remarks>
/// <param name="TaskId">"Görevsiz" satırında null.</param>
public record TaskChoice(Guid? TaskId, string Title)
{
    public static readonly TaskChoice None = new(null, "Görevsiz");

    public static TaskChoice For(UserTask task) => new(task.Id, task.Title);

    /// <summary>Ekran okuyucular satırı bu metinle okur.</summary>
    public override string ToString() => Title;
}
