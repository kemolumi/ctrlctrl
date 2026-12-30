using Desktop.Models;
using Desktop.Resources;
using Nefarius.ViGEm.Client.Targets.Xbox360;
using System.Windows.Controls;

namespace Desktop.Helpers
{
    public interface IControllerEntry { }

    public sealed record ButtonInput(string Name, XboxInputSymbol Symbol, Xbox360Button KeyCode) : IControllerEntry;
    public sealed record TriggerInput(string Name, XboxInputSymbol Symbol, Xbox360Slider KeyCode) : IControllerEntry;
    public sealed record JoystickInput(string Name, XboxInputSymbol Symbol, byte KeyCode) : IControllerEntry;

    public sealed record ControllerSeparator : IControllerEntry;

    public static class XboxInputsCategories
    {
        public static IReadOnlyList<IControllerEntry> Buttons { get; } = [
            new ButtonInput("A", XboxInputSymbol.XboxButtonA, Xbox360Button.A),
            new ButtonInput("B", XboxInputSymbol.XboxButtonB, Xbox360Button.B),
            new ButtonInput("X", XboxInputSymbol.XboxButtonX, Xbox360Button.X),
            new ButtonInput("Y", XboxInputSymbol.XboxButtonY, Xbox360Button.Y),
            new ControllerSeparator(),
            new ButtonInput("Start", XboxInputSymbol.XboxButtonStart, Xbox360Button.Start),
            new ButtonInput("Back", XboxInputSymbol.XboxButtonBack, Xbox360Button.Back),
            new ButtonInput("Guide", XboxInputSymbol.XboxGuide, Xbox360Button.Guide),
            new ControllerSeparator(),
            new ButtonInput("Left Shoulder", XboxInputSymbol.XboxLb, Xbox360Button.LeftShoulder),
            new ButtonInput("Right Shoulder", XboxInputSymbol.XboxRb, Xbox360Button.RightShoulder),
        ];

        public static IReadOnlyList<IControllerEntry> Triggers { get; } = [
            new TriggerInput("Left Trigger", XboxInputSymbol.XboxLt, Xbox360Slider.LeftTrigger),
            new TriggerInput("Right Trigger", XboxInputSymbol.XboxRt, Xbox360Slider.RightTrigger),
        ];

        public static IReadOnlyList<IControllerEntry> DPads { get; } = [
            new ButtonInput("D-Pad Up", XboxInputSymbol.XboxDpadUpOutline, Xbox360Button.Up),
            new ButtonInput("D-Pad Down", XboxInputSymbol.XboxDpadDownOutline, Xbox360Button.Down),
            new ButtonInput("D-Pad Left", XboxInputSymbol.XboxDpadLeftOutline, Xbox360Button.Left),
            new ButtonInput("D-Pad Right", XboxInputSymbol.XboxDpadRightOutline, Xbox360Button.Right),
        ];

        public static IReadOnlyList<IControllerEntry> Joysticks { get; } = [
            new JoystickInput("Left Joystick", XboxInputSymbol.XboxStickL, 0),
            new JoystickInput("Right Joystick", XboxInputSymbol.XboxStickR, 1),
            new ControllerSeparator(),
            new ButtonInput("Left Thumb", XboxInputSymbol.XboxStickLPress, Xbox360Button.LeftThumb),
            new ButtonInput("Right Thumb", XboxInputSymbol.XboxStickRPress, Xbox360Button.RightThumb),
        ];
    }
    public class InputStyleSelector : StyleSelector
    {
        public required Style InputStyle { get; set; }
        public required Style SeparatorStyle { get; set; }

        public override Style SelectStyle(object item, DependencyObject container)
            => item is ControllerSeparator ? SeparatorStyle : InputStyle;
    }
}
