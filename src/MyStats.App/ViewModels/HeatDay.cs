namespace MyStats.App;

/// <summary>Isı haritasının bir karesi, yani bir gün.</summary>
/// <param name="Level">0 (çalışılmadı) ile 4 (en çok) arası. Henüz gelmemiş günde null, o kare çizilmez.</param>
/// <param name="Description">Üstüne gelince çıkan ve ekran okuyucunun söylediği yazı.</param>
public record HeatDay(int? Level, bool IsToday, string Description)
{
    public override string ToString() => Description;
}
