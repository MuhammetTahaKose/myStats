using System.Windows;
using Microsoft.Win32;

namespace MyStats.App;

/// <summary>Pencereleri Windows'un kendi mesaj kutusuyla açar.</summary>
public class MessageBoxDialogs : IDialogs
{
    private const string BackupFilter = "myStats yedeği (*.db)|*.db";

    public void ShowError(string message) =>
        MessageBox.Show(message, "myStats", MessageBoxButton.OK, MessageBoxImage.Warning);

    // Enter'a yanlışlıkla basılırsa bir şey silinmesin diye varsayılan düğme Hayır'dır.
    public bool Confirm(string question) =>
        MessageBox.Show(question, "myStats", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No)
            == MessageBoxResult.Yes;

    public string? ChooseBackupTarget(string suggestedName)
    {
        SaveFileDialog dialog = new()
        {
            Title = "Yedeğin yerini seç", FileName = suggestedName, DefaultExt = ".db", Filter = BackupFilter,
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? ChooseBackup()
    {
        OpenFileDialog dialog = new() { Title = "Geri yüklenecek yedeği seç", Filter = BackupFilter };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}
