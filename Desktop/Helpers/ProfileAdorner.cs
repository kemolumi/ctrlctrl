using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace Desktop.Helpers
{
    public class ProfileAdorner : Adorner
    {
        private static readonly double thumbSize = 8;
        private static readonly double thumbCenter = thumbSize / 2.0;
        private readonly VisualCollection _visuals;
        private readonly Thumb _moveThumb, _topLeft, _topRight, _bottomLeft, _bottomRight;

        private readonly Canvas _parentCanvas;

        private readonly Transform _transform;

        private TransformSnapshot _snapTransform;
        private double _passDWidth, _passDHeight, _anchorX, _anchorY;
        private int _dirX = 1, _dirY = 1;
        private bool _keepRatio = false;
        private Point _startMouse;

        private readonly Window _hostWindow = Application.Current.Windows[0];

        public ProfileAdorner(FrameworkElement adornedElement, Transform transform) : base(adornedElement)
        {
            IsClipEnabled = true;

            var element = adornedElement;
            while (VisualTreeHelper.GetParent(element) is not Canvas)
                element = (FrameworkElement)VisualTreeHelper.GetParent(element);

            _parentCanvas = (Canvas)VisualTreeHelper.GetParent(element);

            _transform = transform;
            _snapTransform = _transform.Snapshot();
            _visuals = new VisualCollection(this);

            _moveThumb = new Thumb { Opacity = 0 };
            _moveThumb.DragDelta += OnMoveDragDelta;
            EditorMouseIgnoreHook(_moveThumb);
            _visuals.Add(_moveThumb);

            _topLeft = CreateHandle(Cursors.SizeNWSE, (dx, dy) => OnResize(-dx, -dy));
            _topRight = CreateHandle(Cursors.SizeNESW, (dx, dy) => OnResize(dx, -dy));
            _bottomLeft = CreateHandle(Cursors.SizeNESW, (dx, dy) => OnResize(-dx, dy));
            _bottomRight = CreateHandle(Cursors.SizeNWSE, OnResize);
        }

        private Thumb CreateHandle(Cursor cursor, Action<double, double> onDrag)
        {
            var thumb = new Thumb
            {
                Width = thumbSize,
                Height = thumbSize,
                Cursor = cursor,
                Background = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(13, 153, 255)),
                BorderThickness = new Thickness(2),
                RenderTransformOrigin = new Point(0.5, 0.5),
            };
            thumb.DragDelta += (s, e) =>
            {
                var p = Mouse.GetPosition(_parentCanvas);
                onDrag(p.X - _startMouse.X, p.Y - _startMouse.Y);
            };
            thumb.DragStarted += RememberShape;
            thumb.DragCompleted += StopResizing;

            EditorMouseIgnoreHook(thumb);
            _visuals.Add(thumb);
            return thumb;
        }

        private void RememberShape(object sender, DragStartedEventArgs _)
        {
            _hostWindow.PreviewKeyDown += LockRatio;
            _hostWindow.PreviewKeyUp += ReleaseRatio;

            _startMouse = Mouse.GetPosition(_parentCanvas);

            _snapTransform = _transform.Snapshot();
            _passDWidth = _passDHeight = 0;

            _keepRatio = Keyboard.IsKeyDown(Key.LeftShift);

            bool left = sender == _topLeft || sender == _bottomLeft;
            bool top = sender == _topLeft || sender == _topRight;

            _dirX = left ? -1 : 1;
            _dirY = top ? -1 : 1;
            _anchorX = left ? _snapTransform.X + _snapTransform.Width : _snapTransform.X;
            _anchorY = top ? _snapTransform.Y + _snapTransform.Height : _snapTransform.Y;
        }

        private void StopResizing(object _1, DragCompletedEventArgs _2)
        {
            _hostWindow.PreviewKeyDown -= LockRatio;
            _hostWindow.PreviewKeyUp -= ReleaseRatio;
            _keepRatio = false;
        }

        private void LockRatio(object _1, KeyEventArgs ev)
        {
            if (ev.IsRepeat) return;

            if (ev.Key == Key.LeftShift)
            {
                _keepRatio = true;
                Apply();
            }
        }

        private void ReleaseRatio(object _1, KeyEventArgs ev)
        {
            if (ev.Key == Key.LeftShift)
            {
                _keepRatio = false;
                Apply();
            }
        }

        private void EditorMouseIgnoreHook(Thumb thumb)
        {
            thumb.AddHandler(MouseDownEvent, new MouseButtonEventHandler(ForwardMouseButtons), true);
            thumb.AddHandler(MouseUpEvent, new MouseButtonEventHandler(ForwardMouseButtons), true);
            thumb.AddHandler(MouseWheelEvent, new MouseWheelEventHandler(ForwardWheel), true);
        }

        private void ForwardMouseButtons(object sender, MouseButtonEventArgs e)
        {
            bool down = e.RoutedEvent == Mouse.MouseDownEvent;
            var args = new MouseButtonEventArgs(e.MouseDevice, e.Timestamp, e.ChangedButton);

            Forward(e, args,
                down ? Mouse.PreviewMouseDownEvent : Mouse.PreviewMouseUpEvent,
                down ? Mouse.MouseDownEvent : Mouse.MouseUpEvent);
        }

        private void ForwardWheel(object sender, MouseWheelEventArgs e)
        {
            var args = new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta);
            Forward(e, args, Mouse.PreviewMouseWheelEvent, Mouse.MouseWheelEvent);
        }

        private void Forward(MouseEventArgs original, MouseEventArgs args,
                             RoutedEvent preview, RoutedEvent bubble)
        {
            original.Handled = true;

            var target = AdornedElement.InputHitTest(original.GetPosition(AdornedElement))
                         ?? AdornedElement;

            args.RoutedEvent = preview;
            target.RaiseEvent(args);

            args.RoutedEvent = bubble;
            target.RaiseEvent(args);
        }

        private void OnMoveDragDelta(object sender, DragDeltaEventArgs e)
        {
            _transform.X = Math.Round(_transform.X + e.HorizontalChange);
            _transform.Y = Math.Round(_transform.Y + e.VerticalChange);
        }

        private void OnResize(double dWidth, double dHeight)
        {
            _passDWidth = dWidth;
            _passDHeight = dHeight;
            Apply();
        }

        private void Apply()
        {
            double minWidth = Math.Max(1, 64);
            double minHeight = Math.Max(1, 64);

            double snapshotWidth = Math.Max(_snapTransform.Width, 1);
            double snapshotHeight = Math.Max(_snapTransform.Height, 1);

            double desireWidth = _snapTransform.Width + _passDWidth;
            double desireHeight = _snapTransform.Height + _passDHeight;

            double signWidth = desireWidth < 0 ? -1 : 1;
            double signHeight = desireHeight < 0 ? -1 : 1;

            double absW, absH;

            if (_keepRatio)
            {
                double scale = Math.Max(Math.Abs(desireWidth) / snapshotWidth, Math.Abs(desireHeight) / snapshotHeight);

                double minScale = Math.Max(minWidth / snapshotWidth, minHeight / snapshotHeight);

                scale = Math.Max(minScale, scale);

                absW = snapshotWidth * scale;
                absH = snapshotHeight * scale;
            }
            else
            {
                absW = Math.Max(minWidth, Math.Abs(desireWidth));
                absH = Math.Max(minHeight, Math.Abs(desireHeight));
            }

            desireWidth = signWidth * absW;
            desireHeight = signHeight * absH;

            double movingX = _anchorX + _dirX * desireWidth;
            double movingY = _anchorY + _dirY * desireHeight;

            double x = Math.Min(_anchorX, movingX);
            double y = Math.Min(_anchorY, movingY);

            if (double.IsNaN(x + y + absW + absH) || double.IsInfinity(x + y + absW + absH)) return;

            _transform.X = Math.Round(x);
            _transform.Y = Math.Round(y);
            _transform.Width = Math.Round(absW);
            _transform.Height = Math.Round(absH);
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            var rect = new Rect(AdornedElement.RenderSize);
            var pen = new Pen(new SolidColorBrush(Color.FromRgb(13, 153, 255)), 2);
            drawingContext.DrawRectangle(null, pen, rect);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            _moveThumb.Arrange(new Rect(finalSize));

            _topLeft.Arrange(new Rect(-thumbCenter, -thumbCenter, thumbSize, thumbSize));
            _topRight.Arrange(new Rect(finalSize.Width - thumbCenter, -thumbCenter, thumbSize, thumbSize));
            _bottomLeft.Arrange(new Rect(-thumbCenter, finalSize.Height - thumbCenter, thumbSize, thumbSize));
            _bottomRight.Arrange(new Rect(finalSize.Width - thumbCenter, finalSize.Height - thumbCenter, thumbSize, thumbSize));

            return finalSize;
        }

        protected override int VisualChildrenCount => _visuals.Count;
        protected override Visual GetVisualChild(int index) => _visuals[index];
    }
}
