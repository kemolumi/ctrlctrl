using System.Diagnostics;
using System.Windows.Controls;
using System.Windows.Media;

namespace Desktop.Helpers
{
    public static class FileIcon
    {
        public static readonly DependencyProperty PathProperty = DependencyProperty.RegisterAttached(
            "Path", typeof(string), typeof(FileIcon), new PropertyMetadata(null, OnChanged));

        public static readonly DependencyProperty SizeProperty = DependencyProperty.RegisterAttached(
            "Size", typeof(int), typeof(FileIcon), new PropertyMetadata(32, OnChanged));

        public static readonly DependencyProperty GroupIndexProperty = DependencyProperty.RegisterAttached(
            "GroupIndex", typeof(int), typeof(FileIcon), new PropertyMetadata(0, OnChanged));

        private static readonly DependencyProperty VersionProperty = DependencyProperty.RegisterAttached(
            "Version", typeof(int), typeof(FileIcon), new PropertyMetadata(0));

        public static string? GetPath(DependencyObject o) => (string?)o.GetValue(PathProperty);
        public static void SetPath(DependencyObject o, string? value) => o.SetValue(PathProperty, value);
        public static int GetSize(DependencyObject o) => (int)o.GetValue(SizeProperty);
        public static void SetSize(DependencyObject o, int value) => o.SetValue(SizeProperty, value);
        public static int GetGroupIndex(DependencyObject o) => (int)o.GetValue(GroupIndexProperty);
        public static void SetGroupIndex(DependencyObject o, int value) => o.SetValue(GroupIndexProperty, value);

        private static async void OnChanged(DependencyObject o, DependencyPropertyChangedEventArgs e)
        {
            if (o is not FrameworkElement image) return;
            if (image is not Image && image is not Wpf.Ui.Controls.Image && image is not Wpf.Ui.Controls.ImageIcon) return;

            int version = (int)image.GetValue(VersionProperty) + 1;
            image.SetValue(VersionProperty, version);

            SetSource(image, null);

            int pixels = (int)Math.Ceiling(GetSize(image) * VisualTreeHelper.GetDpi(image).DpiScaleX);
            var source = await IconFetcher.GetAsync(GetPath(image), pixels, GetGroupIndex(image));

            if ((int)image.GetValue(VersionProperty) != version)
                return;

            SetSource(image, source);
        }

        private static void SetSource(FrameworkElement image, ImageSource? source)
        {
            if (image is Image normal)
                normal.Source = source;
            else if (image is Wpf.Ui.Controls.Image wpfUiImage)
                wpfUiImage.Source = source;
            else if (image is Wpf.Ui.Controls.ImageIcon wpfUiImageIcon)
                wpfUiImageIcon.Source = source;
            else
                return;
        }
    }
}
