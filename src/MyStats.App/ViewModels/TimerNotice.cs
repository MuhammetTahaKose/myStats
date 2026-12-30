namespace MyStats.App;

/// <summary>Süre dolunca gösterilecek bildirim. Nasıl gösterileceğine view model değil, onu dinleyen karar verir.</summary>
public record TimerNotice(string Title, string Text);
