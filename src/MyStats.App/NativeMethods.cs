using System.Runtime.InteropServices;

namespace MyStats.App;

/// <summary>.NET'te karşılığı olmayan Windows işlevleri. C#'tan böyle çağırmaya P/Invoke denir.</summary>
internal static partial class NativeMethods
{
    public const int AnyProcess = -1;

    // Pencerenin ek stilleri (extended window styles). Adları Windows belgelerinde GWL_EXSTYLE ve WS_EX_... diye geçer.
    public const int ExtendedStyle = -20;
    public const nint ToolWindow = 0x00000080;
    public const nint NoActivate = 0x08000000;

    public const int HotKeyMessage = 0x0312;
    public const uint NoRepeat = 0x4000;
    public const nint MessageOnly = -3;

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool RegisterHotKey(nint window, int id, uint modifiers, uint key);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool UnregisterHotKey(nint window, int id);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool AllowSetForegroundWindow(int processId);

    [LibraryImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    public static partial nint GetWindowLongPtr(nint window, int index);

    [LibraryImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    public static partial nint SetWindowLongPtr(nint window, int index, nint value);
}
