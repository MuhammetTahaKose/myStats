using System.Windows.Input;

namespace MyStats.App;

/// <summary>Düğmeye basılınca çalışacak metodu taşır. Düğme, metodu değil bu komutu tanır: Command="{Binding StartCommand}"</summary>
/// <remarks>Komutlar her zaman çalıştırılabilir. O an işe yaramayan düğme ekranda hiç gösterilmez.</remarks>
public class RelayCommand(Action execute) : ICommand
{
    // Çalıştırılabilirlik hiç değişmediği için haber verilecek bir şey yoktur, arayüz yine de bu olayı ister.
    public event EventHandler? CanExecuteChanged { add { } remove { } }

    public bool CanExecute(object? parameter) => true;

    public void Execute(object? parameter) => execute();
}
