using System.Globalization;
using MyStats.Domain;

namespace MyStats.App;

/// <summary>Geçmiş listesinin bir satırı: biten seansı ekranda okunacak yazılara çevirir.</summary>
/// <remarks>MainWindow.xaml bu özellikleri adlarıyla okur: {Binding WorkedText} gibi.</remarks>
public class HistoryItem
{
    // Windows'un dili ne olursa olsun ay adları Türkçe yazılır.
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public HistoryItem(FocusSession session)
    {
        DateTimeOffset endedAt = session.EndedAt
            ?? throw new ArgumentException("Bitmemiş seans geçmişte gösterilemez.", nameof(session));

        // Veritabanındaki an UTC'dir, kullanıcıya kendi saatiyle gösterilir.
        StartedAtText = session.StartedAt.ToLocalTime().ToString("d MMM yyyy, HH:mm", Turkish);
        WorkedText = DurationText.Format(session.GetWorked(endedAt));
        IsCompleted = session.IsFinished(endedAt);
        ResultText = IsCompleted ? "Tamamlandı" : "Erken bitti";
    }

    public string StartedAtText { get; }

    public string WorkedText { get; }

    /// <summary>Seçilen sürenin tamamı çalışıldıysa doğru, seans erken bitirildiyse yanlış olur.</summary>
    public bool IsCompleted { get; }

    public string ResultText { get; }

    /// <summary>Ekran okuyucular satırı bu metinle okur.</summary>
    public override string ToString() => $"{WorkedText}, {StartedAtText}, {ResultText}";
}
