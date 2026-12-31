using System.Windows;

namespace MyStats.App.Tests;

public class MiniTimerPlaceTests
{
    // Soldaki ikinci ekranda koordinatlar eksi olur.
    private static readonly Rect Area = new(-1000, 0, 1000, 700);

    [Theory]
    [InlineData(-500, 300, -500, 300)]
    [InlineData(-1200, 300, -1000, 300)]
    [InlineData(-50, 300, -200, 300)]
    [InlineData(-500, -30, -500, 0)]
    [InlineData(-500, 900, -500, 660)]
    public void Window_StaysInsideScreen(double x, double y, double expectedX, double expectedY)
    {
        Point place = MiniTimerWindow.KeepInside(new Point(x, y), new Size(200, 40), Area);

        Assert.Equal(new Point(expectedX, expectedY), place);
    }

    [Fact]
    public void WindowBiggerThanScreen_StartsAtCorner()
    {
        Assert.Equal(new Point(-1000, 0), MiniTimerWindow.KeepInside(new Point(0, 0), new Size(2000, 900), Area));
    }
}
