using MyStats.Domain;

namespace MyStats.Data;

/// <summary>Geçmişin bir kaydı: biten seans ve görevinin adı.</summary>
/// <param name="TaskTitle">Görevsiz seansta null. Görev sonradan silinse de adı gelir.</param>
public record HistoryEntry(FocusSession Session, string? TaskTitle);
