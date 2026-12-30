using System.Runtime.InteropServices;

namespace MyStats.App;

/// <summary>.NET'te karşılığı olmayan Windows işlevleri. C#'tan böyle çağırmaya P/Invoke denir.</summary>
internal static partial class NativeMethods
{
    public const int AnyProcess = -1;

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool AllowSetForegroundWindow(int processId);
}
