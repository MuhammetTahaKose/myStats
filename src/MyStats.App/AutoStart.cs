using Microsoft.Win32;

namespace MyStats.App;

/// <summary>
/// Uygulamayı Windows'un başlangıç listesine yazar. Liste, kayıt defterinin (registry) kullanıcıya ait bölümündedir,
/// bu yüzden yönetici izni gerekmez.
/// </summary>
/// <param name="name">Listedeki ad.</param>
/// <param name="programPath">Başlatılacak .exe dosyası.</param>
/// <param name="keyPath">Listenin yeri. Testler başka bir yer verir.</param>
public class AutoStart(string name, string programPath, string keyPath = AutoStart.WindowsList) : IAutoStart
{
    /// <summary>Bu parametreyle açılan uygulama pencere göstermez, tepside bekler.</summary>
    public const string TrayArgument = "--tray";

    private const string WindowsList = @"Software\Microsoft\Windows\CurrentVersion\Run";

    // Tırnaklar olmasa klasör adındaki boşluk, yolu ikiye bölerdi.
    private readonly string _command = $"\"{programPath}\" {TrayArgument}";

    /// <summary>Dosya taşındıysa listedeki eski yol işe yaramaz, o zaman da false döner.</summary>
    public bool IsEnabled
    {
        get
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(keyPath);

            return key?.GetValue(name) as string == _command;
        }
    }

    public void Set(bool isEnabled)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(keyPath);

        if (isEnabled)
        {
            key.SetValue(name, _command);
        }
        else
        {
            key.DeleteValue(name, throwOnMissingValue: false);
        }
    }
}
