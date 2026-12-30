using System.Windows.Input;
using System.Windows.Interop;

namespace MyStats.App;

/// <summary>
/// Hangi program önde olursa olsun çalışan kısayol. Windows, tuşlara basılınca bu nesnenin penceresine ileti gönderir.
/// </summary>
/// <remarks>Tuşlar dinlenmez: Windows yalnızca kaydedilen birleşimi haber verir, yazılanlar uygulamaya gelmez.</remarks>
public sealed class GlobalShortcut : IDisposable
{
    private const int Id = 1;

    // Yalnızca ileti alan, ekranda hiç görünmeyen pencere (message-only window).
    private readonly HwndSource _window = new(new HwndSourceParameters { ParentWindow = NativeMethods.MessageOnly });
    private readonly Action _pressed;

    public GlobalShortcut(ModifierKeys modifiers, Key key, Action pressed)
    {
        _pressed = pressed;
        _window.AddHook(ReadMessage);

        // NoRepeat: tuş basılı tutulunca seans durmadan başlayıp duraklamasın.
        IsRegistered = NativeMethods.RegisterHotKey(
            _window.Handle, Id, (uint)modifiers | NativeMethods.NoRepeat, (uint)KeyInterop.VirtualKeyFromKey(key));
    }

    /// <summary>false: birleşimi başka bir program kullanıyor. Uygulama kısayolsuz çalışır.</summary>
    public bool IsRegistered { get; }

    public void Dispose()
    {
        if (IsRegistered)
        {
            NativeMethods.UnregisterHotKey(_window.Handle, Id);
        }

        _window.Dispose();
    }

    private nint ReadMessage(nint window, int message, nint wParam, nint lParam, ref bool handled)
    {
        if (message == NativeMethods.HotKeyMessage)
        {
            handled = true;
            _pressed();
        }

        return 0;
    }
}
