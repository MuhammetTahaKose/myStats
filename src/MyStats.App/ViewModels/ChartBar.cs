namespace MyStats.App;

/// <summary>Grafikteki çubuğun türü. Rengi XAML seçer.</summary>
public enum BarKind
{
    Empty,
    Normal,

    /// <summary>Öne çıkan çubuğun yanında geri planda kalan.</summary>
    Dim,

    /// <summary>En yüksek değer.</summary>
    Best,

    /// <summary>İçinde bulunulan gün.</summary>
    Now,
}

/// <summary>Çubuk grafiğin bir çubuğu.</summary>
/// <param name="Text">Çubuğun üstündeki sayı, gösterilmeyecekse boş.</param>
/// <param name="Ratio">En uzun çubuğa göre boyu, 0 ile 1 arası.</param>
/// <param name="Description">Ekran okuyucunun söylediği ve üstüne gelince çıkan cümle.</param>
/// <param name="Day">Tıklanınca seçilecek gün. Çubuk bir gün değilse veya gün henüz gelmediyse null.</param>
public record ChartBar(string Label, string Text, double Ratio, BarKind Kind, string Description, DateOnly? Day = null)
{
    // Hiç çalışma yoksa en uzun değer 0'dır ve bölme yapılamaz.
    public static double GetRatio(TimeSpan value, TimeSpan longest) =>
        longest == TimeSpan.Zero ? 0 : value / longest;

    /// <summary>Ekran okuyucular çubuğu bu metinle okur.</summary>
    public override string ToString() => Description;
}
