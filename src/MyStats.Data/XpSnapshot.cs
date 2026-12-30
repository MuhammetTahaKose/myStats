namespace MyStats.Data;

/// <summary>XP kayıtlarının okunduğu andaki özeti. Seviye ve seri bu iki değerden hesaplanır.</summary>
/// <param name="TotalXp">Bütün hareketlerin toplamı.</param>
/// <param name="WorkedDays">En az bir seansın XP verdiği yerel günler, eskiden yeniye.</param>
public record XpSnapshot(int TotalXp, IReadOnlyList<DateOnly> WorkedDays);
