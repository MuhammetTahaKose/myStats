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
public record ChartBar(string Label, string Text, double Ratio, BarKind Kind, string Description)
{
    /// <summary>Ekran okuyucular çubuğu bu metinle okur.</summary>
    public override string ToString() => Description;
}
