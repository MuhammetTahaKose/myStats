using System.Windows;
using System.Windows.Controls;

namespace MyStats.App;

/// <summary>
/// Yazıları eşit genişlikteki sütunların başına dizer. Sütunundan uzun olan yazı sağındaki boş sütunlara taşar.
/// </summary>
/// <remarks>
/// Hazır kutular (Grid, UniformGrid) yazıyı sütununda keserdi. Burada son sütundaki yazı içeri kayar,
/// birbirine değecek iki yazıdan soldaki gizlenir.
/// </remarks>
public class MonthLabelPanel : Panel
{
    protected override Size MeasureOverride(Size availableSize)
    {
        double height = 0;

        foreach (UIElement label in InternalChildren)
        {
            label.Measure(new Size(double.PositiveInfinity, availableSize.Height));
            height = Math.Max(height, label.DesiredSize.Height);
        }

        // Genişlik istemez: sütunların genişliğini altındaki harita belirler.
        return new Size(0, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        double columnWidth = finalSize.Width / Math.Max(1, InternalChildren.Count);

        // Sağdan sola gidilir: yer yetmezse yeni ay kalır, eskisi gizlenir.
        double nextLeft = finalSize.Width;

        for (int column = InternalChildren.Count - 1; column >= 0; column--)
        {
            UIElement label = InternalChildren[column];
            double width = label.DesiredSize.Width;
            double left = Math.Max(0, Math.Min(column * columnWidth, finalSize.Width - width));
            bool fits = left + width <= nextLeft;

            // Boyu sıfır olan yazı çizilmez.
            label.Arrange(fits ? new Rect(left, 0, width, finalSize.Height) : new Rect());

            if (fits && width > 0)
            {
                nextLeft = left;
            }
        }

        return finalSize;
    }
}
