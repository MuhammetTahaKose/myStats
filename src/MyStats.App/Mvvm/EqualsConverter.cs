using System.Globalization;
using System.Windows.Data;

namespace MyStats.App;

/// <summary>
/// Bir RadioButton grubunu tek bir özelliğe bağlar. Özellik, düğmenin değerine (ConverterParameter) eşitse düğme seçilidir.
/// </summary>
public class EqualsConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Equals(value, parameter);

    // Seçimi kalkan düğme bir şey yazmaz, yeni değeri seçilen düğme yazar.
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true ? parameter : Binding.DoNothing;
}
