using System.ComponentModel.DataAnnotations.Schema;

namespace Desktop.Helpers
{
    [ComplexType]
    public partial class Transform : ObservableObject
    {
        [ObservableProperty]
        public partial double X { get; set; }

        [ObservableProperty]
        public partial double Y { get; set; }

        [ObservableProperty]
        public partial double Width { get; set; }

        [ObservableProperty]
        public partial double Height { get; set; }

        public static Transform SquareAtPoint(Point pointer, double dimension) => new()
        {
            Width = dimension,
            Height = dimension,
            X = Math.Round(pointer.X - dimension / 2),
            Y = Math.Round(pointer.Y - dimension / 2)
        };

        public TransformSnapshot Snapshot()
        {
            return new()
            {
                X = X,
                Y = Y,
                Width = Width,
                Height = Height,
            };
        }
    }

    public class TransformSnapshot
    {
        public double X;
        public double Y;
        public double Width;
        public double Height;
    }

    public interface IKeyDefinition<T, P>
    {
        public T KeyCode { get; set; }
        public P Properties { get; set; }
        public Transform Transform { get; set; }
    }

    [ComplexType]
    public partial class OptionalFeature<T>(bool enabled, T value) : ObservableObject
    {
        [ObservableProperty]
        public partial bool Enabled { get; set; } = enabled;
        [ObservableProperty]
        public partial T Value { get; set; } = value;
    }
}
