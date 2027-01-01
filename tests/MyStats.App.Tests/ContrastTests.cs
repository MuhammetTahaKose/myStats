using System.Windows;
using System.Windows.Media;

namespace MyStats.App.Tests;

/// <summary>
/// Yazı ile zeminin kontrastı WCAG AA ölçütüne göre en az 4,5 olmalıdır. Renk değiştirilirken gözle fark edilmeyen düşüşü bu test yakalar.
/// </summary>
public class ContrastTests
{
    [Theory]
    [InlineData("TextBrush", "WindowBrush")]
    [InlineData("TextBrush", "CardBrush")]
    [InlineData("TextBrush", "RingTrackBrush")]
    [InlineData("TextBrush", "ControlHoverBrush")]
    [InlineData("MutedTextBrush", "WindowBrush")]
    [InlineData("MutedTextBrush", "CardBrush")]
    [InlineData("MutedTextBrush", "ControlHoverBrush")]
    [InlineData("ErrorTextBrush", "WindowBrush")]
    [InlineData("ErrorTextBrush", "CardBrush")]
    [InlineData("OnAccentBrush", "AccentBrush")]
    [InlineData("OnAccentBrush", "AccentHoverBrush")]
    public void Text_IsReadable(string text, string background) => Sta.Run(() =>
    {
        double ratio = GetContrast(ReadColor(text), ReadColor(background));

        Assert.True(ratio >= 4.5, $"{text} / {background}: {ratio:0.00}");
    });

    // Yazı olmayan işaretlerde WCAG AA ölçütü 3'tür. Renkler Controls.xaml'deki DaySquare stilindeki gibidir.
    [Theory]
    [InlineData("TextBrush", "Heat0Brush")]
    [InlineData("TextBrush", "Heat1Brush")]
    [InlineData("TextBrush", "Heat2Brush")]
    [InlineData("WindowBrush", "Heat3Brush")]
    [InlineData("WindowBrush", "Heat4Brush")]
    public void SelectedDayDot_IsVisible(string dot, string square) => Sta.Run(() =>
    {
        double ratio = GetContrast(ReadColor(dot), ReadColor(square));

        Assert.True(ratio >= 3, $"{dot} / {square}: {ratio:0.00}");
    });

    [Fact]
    public void GetContrast_BlackOnWhite_IsHighest() => Assert.Equal(21, GetContrast(Colors.Black, Colors.White), precision: 5);

    private static Color ReadColor(string key)
    {
        ResourceDictionary colors = (ResourceDictionary)Application.LoadComponent(
            new Uri("/MyStats.App;component/Themes/Colors.xaml", UriKind.Relative));

        return ((SolidColorBrush)colors[key]).Color;
    }

    private static double GetContrast(Color one, Color other)
    {
        double a = GetLuminance(one);
        double b = GetLuminance(other);

        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    // Göz yeşile kırmızıdan, kırmızıya maviden daha duyarlıdır, katsayılar bunu yansıtır.
    private static double GetLuminance(Color color) =>
        0.2126 * ToLinear(color.R) + 0.7152 * ToLinear(color.G) + 0.0722 * ToLinear(color.B);

    private static double ToLinear(byte channel)
    {
        double value = channel / 255.0;

        return value <= 0.03928 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
    }
}
