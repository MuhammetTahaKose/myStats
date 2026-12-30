using System.Windows.Input;

namespace MyStats.App.Tests;

public class GlobalShortcutTests
{
    [Fact]
    public void SameKeys_WorkForOneOwnerUntilReleased() => Sta.Run(() =>
    {
        // Gerçek kısayol denenmez, uygulama o sırada açık olabilir.
        using (GlobalShortcut first = Register())
        using (GlobalShortcut second = Register())
        {
            Assert.True(first.IsRegistered);
            Assert.False(second.IsRegistered);
        }

        using GlobalShortcut next = Register();
        Assert.True(next.IsRegistered);
    });

    private static GlobalShortcut Register() =>
        new(ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Shift, Key.F20, () => { });
}
