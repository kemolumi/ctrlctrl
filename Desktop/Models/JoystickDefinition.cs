using Desktop.Helpers;
using System.ComponentModel.DataAnnotations.Schema;
using System.Windows.Media;

namespace Desktop.Models
{
    [ComplexType]
    public partial class JoystickDefinition : ObservableObject, IKeyDefinition<byte, JoystickProperties>
    {
        [ObservableProperty]
        public partial byte KeyCode { get; set; }

        [ObservableProperty]
        public partial Helpers.Transform Transform { get; set; } = new();

        [ObservableProperty]
        public partial JoystickProperties Properties { get; set; } = new();
    }

    [ComplexType]
    public partial class JoystickProperties : ObservableObject
    {
        [ObservableProperty]
        public partial OptionalFeature<double> AccelerationBased { get; set; } = new(false, 0);

        [ObservableProperty]
        public partial bool Filled { get; set; } = false;

        [ObservableProperty]
        public partial double CornerRadius { get; set; } = 9999;

        [ObservableProperty]
        public partial double BorderThickness { get; set; } = 2;

        [ObservableProperty]
        public partial Color BorderColor { get; set; } = Color.FromRgb(217, 217, 217);

        [ObservableProperty]
        public partial Color FilledColor { get; set; } = Color.FromArgb(0, 0, 0, 0);

        [ObservableProperty]
        public partial bool ToggleFillOnDown { get; set; } = false;
    }
}
