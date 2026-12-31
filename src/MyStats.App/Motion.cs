using System.Windows;
using System.Windows.Media.Animation;

namespace MyStats.App;

/// <summary>
/// Ekrandaki hareketler. Windows'ta animasyonlar kapalıysa hareket atlanır, son durum doğrudan görünür.
/// </summary>
public static class Motion
{
    private static readonly IEasingFunction EaseOut = new CubicEase { EasingMode = EasingMode.EaseOut };

    /// <summary>Windows'un "animasyon efektleri" ayarı açık mı?</summary>
    public static bool IsEnabled => SystemParameters.ClientAreaAnimation;

    /// <summary>Bir özelliği verilen değere götürür.</summary>
    /// <param name="property">Sayı tutan bir özellik, örneğin UIElement.OpacityProperty.</param>
    /// <param name="from">Başlangıç değeri. Verilmezse özelliğin o anki değerinden başlar.</param>
    public static void Animate(UIElement element, DependencyProperty property, double to, int milliseconds, double? from = null)
    {
        if (!IsEnabled)
        {
            Set(element, property, to);
            return;
        }

        element.BeginAnimation(property, new DoubleAnimation(to, TimeSpan.FromMilliseconds(milliseconds))
        {
            From = from,
            EasingFunction = EaseOut,
        });
    }

    /// <summary>Özelliği hareketsiz değiştirir. Biten animasyon da yazılan değeri örter, önce o kaldırılır.</summary>
    public static void Set(UIElement element, DependencyProperty property, object value)
    {
        element.BeginAnimation(property, null);
        element.SetValue(property, value);
    }

    /// <summary>
    /// Öğeyi yavaşça gösterir veya gizler. Gizlenen öğe yerini korur ama tıklanamaz ve Tab tuşuyla seçilemez.
    /// </summary>
    public static void FadeTo(UIElement element, bool isVisible, int milliseconds)
    {
        double opacity = isVisible ? 1 : 0;

        if (!IsEnabled)
        {
            Set(element, UIElement.OpacityProperty, opacity);
            Set(element, UIElement.VisibilityProperty, isVisible ? Visibility.Visible : Visibility.Hidden);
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
