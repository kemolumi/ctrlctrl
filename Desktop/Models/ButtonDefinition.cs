using Desktop.Helpers;
using Desktop.Helpers.Converters;
using Nefarius.ViGEm.Client.Targets.Xbox360;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
using System.Windows.Media;

namespace Desktop.Models
{
    [ComplexType]
    public partial class ButtonDefinition : ObservableObject, IKeyDefinition<Xbox360Button, ButtonProperties>
    {
        [ObservableProperty]
        [JsonConverter(typeof(Xbox360ButtonToJsonIntConverter))]
        public partial Xbox360Button KeyCode { get; set; }

        [ObservableProperty]
        public partial Helpers.Transform Transform { get; set; } = new();

        [ObservableProperty]
        public partial ButtonProperties Properties { get; set; } = new();
    }

    [ComplexType]
    public partial class ButtonProperties : ObservableObject
    {
        [ObservableProperty]
        public partial OptionalFeature<int> AutoSpam { get; set; } = new(false, 0);

        [ObservableProperty]
        public partial bool Filled { get; set; } = false;

        [ObservableProperty]
        public partial double CornerRadius { get; set; } = 12;

        [ObservableProperty]
        public partial double BorderThickness { get; set; } = 2;

        [ObservableProperty]
        public partial Color BorderColor { get; set; } = Color.FromRgb(217, 217, 217);

        [ObservableProperty]
        public partial Color FilledColor { get; set; } = Color.FromRgb(217, 217, 217);

        [ObservableProperty]
        public partial bool ToggleFillOnDown { get; set; } = false;
    }
}
