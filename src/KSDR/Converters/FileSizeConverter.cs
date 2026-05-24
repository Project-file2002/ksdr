using System.Globalization;
using System.Windows.Data;

namespace KSDR.Converters;

[ValueConversion(typeof(int), typeof(string))]
public class FileSizeConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is int kb)
            return $"{kb} KB";
        return "0 KB";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
