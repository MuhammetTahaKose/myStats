namespace MyStats.App;

/// <summary>
/// Kullanıcıya açılan pencereler. View model bunların nasıl göründüğünü bilmez:
/// uygulama gerçek pencere açar, testler ise sahtesini verir.
/// </summary>
public interface IDialogs
{
    void ShowError(string message);

    /// <summary>Kullanıcı onaylarsa true döner.</summary>
    bool Confirm(string question);

    /// <summary>Yedeğin yazılacağı dosyanın yolu. Vazgeçilirse null.</summary>
    string? ChooseBackupTarget(string suggestedName);

    /// <summary>Geri yüklenecek yedeğin yolu. Vazgeçilirse null.</summary>
    string? ChooseBackup();
}
