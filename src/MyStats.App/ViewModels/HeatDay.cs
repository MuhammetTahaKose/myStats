namespace MyStats.App;

/// <summary>Isı haritasının bir karesi, yani bir gün.</summary>
/// <param name="Level">0 (çalışılmadı) ile 4 (en çok) arası. Henüz gelmemiş günde null, o kare çizilmez.</param>
/// <param name="Description">Üstüne gelince çıkan ve ekran okuyucunun söylediği yazı.</param>
/// <param name="Day">Tıklanınca seçilecek gün. Henüz gelmemiş günde null.</param>
public record HeatDay(int? Level, bool IsToday, string Description, DateOnly? Day)
{
    public override string ToString() => Description;
}
