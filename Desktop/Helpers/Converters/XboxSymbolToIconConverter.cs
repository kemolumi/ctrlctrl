using Desktop.Resources;
using System.Globalization;
using System.Windows.Data;

namespace Desktop.Helpers.Converters
{
    public sealed class XboxSymbolToIconConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
            new XboxIconMarkup { Symbol = (XboxInputSymbol)value, FontSize = 38 }.ProvideValue(null!);

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
            Binding.DoNothing;
    }
}
