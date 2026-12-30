using System.Globalization;
using MyStats.Data;
using MyStats.Domain;

namespace MyStats.App;

/// <summary>Geçmiş listesinin bir satırı: biten seansı ekranda okunacak yazılara çevirir.</summary>
/// <remarks>MainWindow.xaml bu özellikleri adlarıyla okur: {Binding WorkedText} gibi.</remarks>
public class HistoryItem
{
    // Windows'un dili ne olursa olsun ay adları Türkçe yazılır.
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public HistoryItem(HistoryEntry entry)
    {
        FocusSession session = entry.Session;
        DateTimeOffset endedAt = session.EndedAt
            ?? throw new ArgumentException("Bitmemiş seans geçmişte gösterilemez.", nameof(entry));

        // Veritabanındaki an UTC'dir, kullanıcıya kendi saatiyle gösterilir.
        string startedAt = session.StartedAt.ToLocalTime().ToString("d MMM yyyy, HH:mm", Turkish);
        WorkedText = DurationText.Format(session.GetWorked(endedAt));
        IsCompleted = session.IsFinished(endedAt);
        string result = IsCompleted ? "Tamamlandı" : "Erken bitti";

        // Görev varsa satırın adı odur, tarih alt satıra iner. Görevsiz seansın adı tarihidir.
        Title = entry.TaskTitle ?? startedAt;
        DetailText = entry.TaskTitle == null ? result : $"{result}, {startedAt}";
    }

    /// <summary>Satırın ilk yazısı: görevin adı, görevsizse başlangıç tarihi.</summary>
    public string Title { get; }

    public string WorkedText { get; }

    /// <summary>Seçilen sürenin tamamı çalışıldıysa doğru, seans erken bitirildiyse yanlış olur.</summary>
    public bool IsCompleted { get; }

    public string DetailText { get; }

    /// <summary>Ekran okuyucular satırı bu metinle okur.</summary>
    public override string ToString() => $"{WorkedText}, {Title}, {DetailText}";
}
