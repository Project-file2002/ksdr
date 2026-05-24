using System.Globalization;
using System.Windows.Data;

namespace KSDR.Converters;

public class SizeProgressConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length >= 2 && values[0] is int current && values[1] is int max && max > 0)
            return Math.Clamp((double)current / max, 0, 1);
        return 0.0;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
