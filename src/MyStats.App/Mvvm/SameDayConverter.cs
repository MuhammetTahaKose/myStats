using System.Globalization;
using System.Windows.Data;

namespace MyStats.App;

/// <summary>İki gün aynı mı? İlk değer çizilen gün, ikincisi seçili gündür.</summary>
public class SameDayConverter : IMultiValueConverter
{
    // İkisi de null olunca (gelmemiş gün ve boş seçim) eşit sayılmaz.
    public object Convert(object?[] values, Type targetType, object? parameter, CultureInfo culture) =>
        values[0] is DateOnly day && values[1] is DateOnly selected && day == selected;

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
