using System.Windows;

namespace MyStats.App;

/// <summary>Pencereleri Windows'un kendi mesaj kutusuyla açar.</summary>
public class MessageBoxDialogs : IDialogs
{
    public void ShowError(string message) =>
        MessageBox.Show(message, "myStats", MessageBoxButton.OK, MessageBoxImage.Warning);

    // Enter'a yanlışlıkla basılırsa bir şey silinmesin diye varsayılan düğme Hayır'dır.
    public bool Confirm(string question) =>
        MessageBox.Show(question, "myStats", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No)
            == MessageBoxResult.Yes;
}
