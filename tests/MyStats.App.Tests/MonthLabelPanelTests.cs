using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace MyStats.App.Tests;

public class MonthLabelPanelTests
{
    [Fact]
    public void Label_StartsAtItsColumnAndMayBeWiderThanIt() => Sta.Run(() =>
        Assert.Equal([new(0, 30), new(40, 30)], Arrange(width: 100, 30, 0, 30, 0, 0)));

    [Fact]
    public void LastLabel_MovesInsteadOfBeingCut() => Sta.Run(() =>
        Assert.Equal([new(0, 30), new(50, 50)], Arrange(width: 100, 30, 0, 0, 0, 50)));

    [Fact]
    public void TouchingLabels_KeepTheNewerOne() => Sta.Run(() =>
        Assert.Equal([new(0, 0), new(20, 30)], Arrange(width: 100, 30, 30, 0, 0, 0)));

    [Fact]
    public void Panel_DoesNotAskForWidth() => Sta.Run(() =>
    {
        MonthLabelPanel panel = Create(30, 0, 50);
        panel.Measure(new Size(500, 500));

        Assert.Equal(new Size(0, 16), panel.DesiredSize);
    });

    /// <summary>Verilen genişlikteki yazıları dizer, boş olmayanların yerini döner.</summary>
    private static List<(double Left, double Width)> Arrange(double width, params double[] labels)
    {
        MonthLabelPanel panel = Create(labels);
        panel.Measure(new Size(width, 16));
        panel.Arrange(new Rect(0, 0, width, 16));

        return panel.Children.Cast<FrameworkElement>()
            .Where((_, column) => labels[column] > 0)
            .Select(LayoutInformation.GetLayoutSlot)
            .Select(slot => (slot.Left, slot.Width))
            .ToList();
    }

    private static MonthLabelPanel Create(params double[] labels)
    {
        MonthLabelPanel panel = new();

        foreach (double width in labels)
        {
            panel.Children.Add(new Border { Width = width, Height = 16 });
        }

        return panel;
    }
}
