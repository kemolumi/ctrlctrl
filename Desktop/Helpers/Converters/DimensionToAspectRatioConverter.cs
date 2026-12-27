using System.Globalization;
using System.Windows.Data;

namespace Desktop.Helpers.Converters
{
    public class DimensionToAspectRatioConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values.Length != 2)
                return "0:0";

            return AspectRatio((double)values[0], (double)values[1]);
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
            => throw new NotSupportedException();
        static double Gcf(double a, double b) => b == 0 ? a : Gcf(b, a % b);
        static string AspectRatio(double width, double height)
        {
            if (width <= 0 || height <= 0)
                throw new ArgumentOutOfRangeException(nameof(width), "Width and height must be positive.");

            double gcf = Gcf(width, height);
            return $"{width / gcf}:{height / gcf}";
        }
    }
}
