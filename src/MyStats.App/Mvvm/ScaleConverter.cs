using System.Globalization;
using System.Windows.Data;

namespace MyStats.App;

/// <summary>0 ile 1 arasındaki oranı ekran uzunluğuna çevirir. ConverterParameter, oran 1 iken alınacak uzunluktur.</summary>
public class ScaleConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        (double)value * double.Parse((string)parameter, CultureInfo.InvariantCulture);

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
