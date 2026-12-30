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
        WorkedText = FormatWorked(session.GetWorked(endedAt));
        IsCompleted = session.IsFinished(endedAt);
        ResultText = IsCompleted ? "Tamamlandı" : "Erken bitti";
    }

    public string StartedAtText { get; }

    public string WorkedText { get; }

    /// <summary>Seçilen sürenin tamamı çalışıldıysa doğru, seans erken bitirildiyse yanlış olur.</summary>
    public bool IsCompleted { get; }

    public string ResultText { get; }

    private static string FormatWorked(TimeSpan worked)
    {
        // Aşağı yuvarlanır: 24 dakika 59 saniyede bitirilen seans 25 dakika görünmez.
        int hours = (int)worked.TotalHours;
        int minutes = worked.Minutes;

        if (hours == 0)
        {
            return $"{minutes} dk";
        }

        return minutes == 0 ? $"{hours} sa" : $"{hours} sa {minutes} dk";
    }
}
