using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace MyStats.App;

/// <summary>
/// Özelliği değişince ekrana haber veren nesne. {Binding TimeText} yazan öğe, bu haberi alınca değeri yeniden okur.
/// </summary>
public abstract class ObservableObject : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Değeri yazar. Değer aynıysa haber vermez ve false döner.</summary>
    /// <param name="name">Derleyici, çağıran özelliğin adını kendisi yazar (CallerMemberName).</param>
    protected bool Set<T>(ref T field, T value, [CallerMemberName] string name = "")
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        Notify(name);
        return true;
    }

    /// <summary>Başka bir değerden hesaplanan özelliğin de değiştiğini bildirir.</summary>
    protected void Notify(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
