using System.Globalization;
using System.Windows.Data;

namespace Desktop.Helpers.Converters
{
    public class EventArgsWithObjectConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return (value as RoutedEventArgs, parameter);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}
