using System.Globalization;
using System.Windows.Data;

namespace Desktop.Helpers.Converters
{
    public class PathToFileName : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            int beginSub = ((string)value).LastIndexOf('\\');
            return ((string)value)[(beginSub + 1)..];
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new ArgumentException("Value is not string");
        }
    }
}
