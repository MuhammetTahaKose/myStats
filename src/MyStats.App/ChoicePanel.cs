using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace MyStats.App;

/// <summary>
/// Yan yana duran RadioButton'ların kutusu. Ok tuşu yandaki seçeneği seçer, Tab bütün gruba bir kez uğrar.
/// </summary>
/// <remarks>WPF'te ok tuşu yalnızca klavye odağını taşır, seçimi değiştirmez. Windows'un kendi seçeneklerinde ikisi birlikte değişir.</remarks>
public class ChoicePanel : StackPanel
{
    public ChoicePanel()
    {
        Orientation = Orientation.Horizontal;
        KeyboardNavigation.SetTabNavigation(this, KeyboardNavigationMode.Once);
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);

        int step = e.Key switch
        {
            Key.Right or Key.Down => 1,
            Key.Left or Key.Up => -1,
            _ => 0,
        };

        if (step == 0)
        {
            return;
        }

        List<RadioButton> choices = [.. Children.OfType<RadioButton>()];
        int selected = choices.FindIndex(choice => choice.IsChecked == true);
        RadioButton next = choices[Math.Clamp(selected + step, 0, choices.Count - 1)];

        next.IsChecked = true;
        next.Focus();
        e.Handled = true;
    }

    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnGotKeyboardFocus(e);

        // Tab ile dışarıdan gelindiyse odak ilk düğmeye değil, seçili olana gider.
        bool isFromOutside = e.OldFocus is not RadioButton old || !Children.Contains(old);

        if (isFromOutside && Mouse.LeftButton == MouseButtonState.Released)
        {
            Children.OfType<RadioButton>().FirstOrDefault(choice => choice.IsChecked == true)?.Focus();
        }
    }
}
