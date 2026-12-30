using Microsoft.Win32;

namespace MyStats.App.Tests;

public sealed class AutoStartTests : IDisposable
{
    // Windows'un gerçek listesi değil, testin sildiği geçici bir anahtar.
    private readonly string _keyPath = $@"Software\myStats-test-{Guid.NewGuid()}";

    [Fact]
    public void Set_WritesAndRemovesCommand()
    {
        AutoStart autoStart = Create(@"C:\Program Files\myStats\myStats.exe");
        Assert.False(autoStart.IsEnabled);

        autoStart.Set(true);
        Assert.True(autoStart.IsEnabled);
        Assert.Equal(@"""C:\Program Files\myStats\myStats.exe"" --tray", ReadValue());

        autoStart.Set(false);
        autoStart.Set(false);
        Assert.False(autoStart.IsEnabled);
        Assert.Null(ReadValue());
    }

    [Fact]
    public void MovedProgram_IsNotEnabledUntilSetAgain()
    {
        Create(@"C:\eski\myStats.exe").Set(true);
        AutoStart moved = Create(@"C:\yeni\myStats.exe");
        Assert.False(moved.IsEnabled);

        moved.Set(true);
        Assert.True(moved.IsEnabled);
    }

    public void Dispose() => Registry.CurrentUser.DeleteSubKeyTree(_keyPath, throwOnMissingSubKey: false);

    private AutoStart Create(string programPath) => new("myStats", programPath, _keyPath);

    private object? ReadValue()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(_keyPath);

        return key?.GetValue("myStats");
    }
}
