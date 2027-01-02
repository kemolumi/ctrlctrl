using DependencyPropertyGenerator;
using System.Globalization;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Desktop.Controls
{
    [DependencyProperty<Color>("SelectedColor")]
    public partial class ColorPicker : UserControl
    {
        double _h, _s = 1, _v = 1, _a = 1;
        bool _updating;

        public ColorPicker()
        {
            InitializeComponent();
            Drag(Square, (x, y) => { _s = x; _v = 1 - y; });
            Drag(HueBar, (x, y) => _h = x * 360);
            Drag(AlphaBar, (x, y) => _a = x);
            HexBox.KeyDown += (s, e) => { if (e.Key == Key.Enter) CommitText(); };
            OpacityBox.KeyDown += (s, e) => { if (e.Key == Key.Enter) CommitText(); };
            HexBox.LostKeyboardFocus += (s, e) => CommitText();
            OpacityBox.LostKeyboardFocus += (s, e) => CommitText();
            SizeChanged += (s, e) => Refresh();
            Loaded += (s, e) => Refresh();
        }

        void Drag(FrameworkElement area, Action<double, double> apply)
        {
            void Update(MouseEventArgs e)
            {
                var p = e.GetPosition(area);
                apply(Clamp(p.X / area.ActualWidth), Clamp(p.Y / area.ActualHeight));
                Push();
            }
            area.MouseLeftButtonDown += (s, e) => { area.CaptureMouse(); Update(e); e.Handled = true; };
            area.MouseMove += (s, e) => { if (area.IsMouseCaptured) Update(e); };
            area.MouseLeftButtonUp += (s, e) => area.ReleaseMouseCapture();
        }

        static double Clamp(double v) => Math.Max(0, Math.Min(1, v));

        void Push()
        {
            var c = FromHsv(_h, _s, _v);
            c.A = (byte)Math.Round(_a * 255);
            _updating = true;
            SelectedColor = c;
            _updating = false;
            Refresh();
        }

        partial void OnSelectedColorChanged(Color newValue)
        {
            if (_updating) return;
            double r = newValue.R / 255.0, g = newValue.G / 255.0, b = newValue.B / 255.0;
            double max = Math.Max(r, Math.Max(g, b)), d = max - Math.Min(r, Math.Min(g, b));
            if (d > 0)
            {
                double h = max == r ? (g - b) / d : max == g ? (b - r) / d + 2 : (r - g) / d + 4;
                _h = (h * 60 + 360) % 360;
            }
            _s = max == 0 ? 0 : d / max;
            _v = max;
            _a = newValue.A / 255.0;
            Refresh();
        }

        static Color FromHsv(double h, double s, double v)
        {
            byte F(double n)
            {
                double k = (n + h / 60) % 6;
                return (byte)Math.Round(255 * (v - v * s * Math.Max(0, Math.Min(Math.Min(k, 4 - k), 1))));
            }
            return Color.FromRgb(F(5), F(3), F(1));
        }

        void CommitText()
        {
            var hex = HexBox.Text.Trim().TrimStart('#');
            var c = SelectedColor;
            if (hex.Length == 6 && int.TryParse(hex, NumberStyles.HexNumber, null, out int n))
            {
                c.R = (byte)(n >> 16); c.G = (byte)(n >> 8); c.B = (byte)n;
            }
            if (double.TryParse(OpacityBox.Text, out double pct))
                c.A = (byte)Math.Round(Clamp(pct / 100) * 255);
            if (c != SelectedColor) SelectedColor = c;
            Refresh();
        }

        void Refresh()
        {
            var solid = FromHsv(_h, _s, _v);
            HueFill.Fill = new SolidColorBrush(FromHsv(_h, 1, 1));
            AlphaFill.Background = new LinearGradientBrush(
                Color.FromArgb(0, solid.R, solid.G, solid.B), solid, 0);
            Place(SquareKnob, Square, _s, 1 - _v, solid);
            Place(HueKnob, HueBar, _h / 360, 0.5, FromHsv(_h, 1, 1));
            Place(AlphaKnob, AlphaBar, _a, 0.5, solid);
            HexBox.Text = $"{solid.R:X2}{solid.G:X2}{solid.B:X2}";
            OpacityBox.Text = Math.Round(_a * 100).ToString();
        }

        static void Place(System.Windows.Shapes.Ellipse knob, FrameworkElement area,
                          double x, double y, Color fill)
        {
            knob.Fill = new SolidColorBrush(fill);
            Canvas.SetLeft(knob, x * area.ActualWidth - knob.Width / 2);
            Canvas.SetTop(knob, y * area.ActualHeight - knob.Height / 2);
        }
    }
}
