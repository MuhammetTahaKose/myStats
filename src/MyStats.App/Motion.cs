using System.Windows;
using System.Windows.Media.Animation;

namespace MyStats.App;

/// <summary>
/// Ekrandaki hareketler. Windows'ta animasyonlar kapalıysa hareket atlanır, son durum doğrudan görünür.
/// </summary>
public static class Motion
{
    private static readonly IEasingFunction EaseOut = new CubicEase { EasingMode = EasingMode.EaseOut };

    /// <summary>Bir özelliği şu anki değerinden verilen değere götürür.</summary>
    /// <param name="property">Sayı tutan bir özellik, örneğin UIElement.OpacityProperty.</param>
    public static void Animate(UIElement element, DependencyProperty property, double to, int milliseconds)
    {
        if (!SystemParameters.ClientAreaAnimation)
        {
            // Süren animasyon, özelliğe yazılan değeri örter. Önce o kaldırılır.
            element.BeginAnimation(property, null);
            element.SetValue(property, to);
            return;
        }

        element.BeginAnimation(property, new DoubleAnimation(to, TimeSpan.FromMilliseconds(milliseconds))
        {
            EasingFunction = EaseOut,
        });
    }

    /// <summary>
    /// Öğeyi yavaşça gösterir veya gizler. Gizlenen öğe yerini korur ama tıklanamaz ve Tab tuşuyla seçilemez.
    /// </summary>
    public static void FadeTo(UIElement element, bool isVisible, int milliseconds)
    {
        double opacity = isVisible ? 1 : 0;

        if (!SystemParameters.ClientAreaAnimation)
        {
            element.BeginAnimation(UIElement.OpacityProperty, null);
            element.BeginAnimation(UIElement.VisibilityProperty, null);
            element.Opacity = opacity;
            element.Visibility = isVisible ? Visibility.Visible : Visibility.Hidden;
            return;
        }

        // Görünürken hemen açılır, gizlenirken solma bitince kapanır.
        ObjectAnimationUsingKeyFrames visibility = new();
        visibility.KeyFrames.Add(new DiscreteObjectKeyFrame(
            isVisible ? Visibility.Visible : Visibility.Hidden,
            TimeSpan.FromMilliseconds(isVisible ? 0 : milliseconds)));

        element.BeginAnimation(UIElement.VisibilityProperty, visibility);
        element.BeginAnimation(
            UIElement.OpacityProperty,
            new DoubleAnimation(opacity, TimeSpan.FromMilliseconds(milliseconds)) { EasingFunction = EaseOut });
    }
}
