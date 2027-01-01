using DependencyPropertyGenerator;
using Desktop.Helpers;
using Desktop.Models;
using StateManagement;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace Desktop.Controls
{
    [DependencyProperty<ProfileDefinition>("Profile")]
    [DependencyProperty<bool>("IsEditable", DefaultValue = false)]
    [DependencyProperty<bool>("ShouldCanvasClip", DefaultValue = true, IsReadOnly = true)]
    public partial class ProfileLayout : UserControl
    {
        private Grid? _layoutGrid;
        private (ItemsControl? Element, string ClipKey) _buttonsLayout;
        private (ItemsControl? Element, string ClipKey) _triggersLayout;
        private (ItemsControl? Element, string ClipKey) _joysticksLayout;
        private readonly ConditionalWeakTable<FrameworkElement, ProfileAdorner> _elementAdorner = [];
        private (FrameworkElement Element, object Definition, ProfileAdorner Adorner)? _activeAdorner;
        private UndoService<ProfileDefinition?>? _undoer;
        private byte[] _profileCache = [];
        private bool _ignoreToken = false;

        private readonly Lock _lifecycleLock = new();
        private bool _initialized = false;


        public ProfileLayout()
        {
            InitializeComponent();
        }

        partial void OnIsEditableChanged(bool newValue)
        {
            ShouldCanvasClip = !newValue;

            if (newValue)
                InitializeComponents();

            if (!newValue)
                TeardownComponents();
        }

        [RelayCommand]
        private void RecordState()
        {
            if (Interlocked.Exchange(ref _ignoreToken, false))
                return;

            var request = JsonSerializer.SerializeToUtf8Bytes(Profile);

            if (_profileCache.SequenceEqual(request))
                return;

            _profileCache = request;
            _undoer?.RecordState();
        }

        private void RecordState(object? _1, PropertyChangedEventArgs _2) => RecordState();
        private void RecordState(object? _1, NotifyCollectionChangedEventArgs _2) => RecordState();
        private void RecordState(object? _1, MouseButtonEventArgs _2) => RecordState();

        partial void OnProfileChanged() => InitializeComponents();

        [RelayCommand]
        private void InitializeComponents()
        {
            lock (_lifecycleLock)
            {
                if (!IsEditable || Profile is null || _initialized)
                    return;

                _layoutGrid = (Grid?)FindName("LayoutGrid");
                _buttonsLayout = ((ItemsControl?)FindName("ButtonsLayout"), "Ctrlctrl.Button");
                _triggersLayout = ((ItemsControl?)FindName("TriggersLayout"), "Ctrlctrl.Trigger");
                _joysticksLayout = ((ItemsControl?)FindName("JoysticksLayout"), "Ctrlctrl.Joystick");

                _undoer = new(
                (out state) =>
                {
                    if (_profileCache.Length == 0)
                        _profileCache = JsonSerializer.SerializeToUtf8Bytes(Profile);

                    state = JsonSerializer.Deserialize<ProfileDefinition>(_profileCache);
                },
                state =>
                {
                    if (state is null)
                        return;

                    var source = JsonSerializer.Deserialize<ProfileDefinition>(JsonSerializer.SerializeToUtf8Bytes(state));
                    if (source is null)
                        return;

                    DeepCopier.CopyInto(source, Profile);
                }
                );
                Profile.PropertyChanged += RecordState;
                Profile.Buttons.CollectionChanged += RecordState;
                Profile.Triggers.CollectionChanged += RecordState;
                Profile.Joysticks.CollectionChanged += RecordState;

                _initialized = true;
            }
        }

        [RelayCommand]
        private void TeardownComponents()
        {
            lock (_lifecycleLock)
            {
                if (!_initialized)
                    return;

                Profile?.PropertyChanged -= RecordState;
                Profile?.Buttons.CollectionChanged -= RecordState;
                Profile?.Triggers.CollectionChanged -= RecordState;
                Profile?.Joysticks.CollectionChanged -= RecordState;

                _initialized = false;
            }
        }

        [RelayCommand]
        public void RequestAdorner((RoutedEventArgs Ev, object Definition) args)
        {
            if (args.Ev is not MouseButtonEventArgs ev)
                return;
            if (!IsEditable)
                return;

            if (ev.ChangedButton == MouseButton.Middle)
                return;

            if (ev.Source is not Decorator source)
                return;

            var layoutAdornerLayer = AdornerLayer.GetAdornerLayer(_layoutGrid);

            if (_activeAdorner is not null)
                layoutAdornerLayer.Remove(_activeAdorner.Value.Adorner);

            if (_elementAdorner.TryGetValue(source, out var adorner))
            {
                _activeAdorner = (source, args.Definition, adorner);
                layoutAdornerLayer.Add(adorner);
            }
            else
            {
                ProfileAdorner? newAdorner = null;
                if (args.Definition is ButtonDefinition button)
                    newAdorner = new ProfileAdorner(source, button.Transform);
                if (args.Definition is TriggerDefinition trigger)
                    newAdorner = new ProfileAdorner(source, trigger.Transform);
                if (args.Definition is JoystickDefinition joystick)
                    newAdorner = new ProfileAdorner(source, joystick.Transform);

                if (newAdorner is null)
                    return;

                _activeAdorner = (source, args.Definition, newAdorner);
                _elementAdorner.AddOrUpdate(source, newAdorner);
                layoutAdornerLayer.Add(newAdorner);
            }

            args.Ev.Handled = true;
        }

        [RelayCommand]
        private void DeleteKey()
        {
            if (!IsEditable)
                return;

            if (_activeAdorner is null)
                return;

            if (_activeAdorner.Value.Definition is ButtonDefinition button)
                Profile?.Buttons.Remove(button);
            if (_activeAdorner.Value.Definition is TriggerDefinition trigger)
                Profile?.Triggers.Remove(trigger);
            if (_activeAdorner.Value.Definition is JoystickDefinition joystick)
                Profile?.Joysticks.Remove(joystick);

            _activeAdorner = null;
        }

        [RelayCommand]
        private void UndoKey()
        {
            if (_undoer is null || !_undoer.CanUndo)
                return;

            Volatile.Write(ref _ignoreToken, true);
            _undoer.Undo();
        }

        [RelayCommand]
        private void RedoKey()
        {
            if (_undoer is null || !_undoer.CanRedo)
                return;

            Volatile.Write(ref _ignoreToken, true);
            _undoer.Redo();
        }

        [RelayCommand]
        private void CopyKey()
        {
            if (_activeAdorner is null)
                return;

            if (_activeAdorner.Value.Definition is ButtonDefinition button)
                Clipboard.SetDataAsJson(_buttonsLayout.ClipKey, button);
            if (_activeAdorner.Value.Definition is TriggerDefinition trigger)
                Clipboard.SetDataAsJson(_triggersLayout.ClipKey, trigger);
            if (_activeAdorner.Value.Definition is JoystickDefinition joystick)
                Clipboard.SetDataAsJson(_joysticksLayout.ClipKey, joystick);
        }

        [RelayCommand]
        private void CutKey()
        {
            if (_activeAdorner is null)
                return;

            if (_activeAdorner.Value.Definition is ButtonDefinition button)
                Clipboard.SetDataAsJson(_buttonsLayout.ClipKey, button);
            if (_activeAdorner.Value.Definition is TriggerDefinition trigger)
                Clipboard.SetDataAsJson(_triggersLayout.ClipKey, trigger);
            if (_activeAdorner.Value.Definition is JoystickDefinition joystick)
                Clipboard.SetDataAsJson(_joysticksLayout.ClipKey, joystick);

            DeleteKey();
        }

        [RelayCommand]
        private void PasteKey()
        {
            if (Profile is null)
                return;

            DependencyObject? element = null;
            object? definition = null;

            if (Clipboard.TryGetData(_buttonsLayout.ClipKey, out ButtonDefinition? button))
            {
                Profile.Buttons.Add(button);
                _buttonsLayout.Element?.UpdateLayout();
                definition = button;
                element = _buttonsLayout.Element?.ItemContainerGenerator.ContainerFromIndex(Profile.Buttons.Count - 1);
            }

            if (Clipboard.TryGetData(_triggersLayout.ClipKey, out TriggerDefinition? trigger))
            {
                Profile.Triggers.Add(trigger);
                _triggersLayout.Element?.UpdateLayout();
                definition = trigger;
                element = _triggersLayout.Element?.ItemContainerGenerator.ContainerFromIndex(Profile.Triggers.Count - 1);
            }

            if (Clipboard.TryGetData(_joysticksLayout.ClipKey, out JoystickDefinition? joystick))
            {
                Profile.Joysticks.Add(joystick);
                _joysticksLayout.Element?.UpdateLayout();
                definition = joystick;
                element = _joysticksLayout.Element?.ItemContainerGenerator.ContainerFromIndex(Profile.Joysticks.Count - 1);
            }

            if (element is null || definition is null)
                return;

            // Get the actual underlying Border.
            element = VisualTreeHelper.GetChild(element, 0);

            // Place the adorner oon the newly created element.
            MouseButtonEventArgs mouseDownEvent = new(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
            {
                RoutedEvent = MouseDownEvent,
                Source = element
            };

            RequestAdorner((mouseDownEvent, definition));
        }

        [RelayCommand]
        private void LayoutFocus(MouseButtonEventArgs? ev)
        {
            if (!IsEditable)
                return;

            if (ev?.Source is not FrameworkElement source)
                return;

            source.Focus();

            var layoutAdornerLayer = AdornerLayer.GetAdornerLayer(_layoutGrid);

            if (_activeAdorner is not null)
                layoutAdornerLayer.Remove(_activeAdorner.Value.Adorner);
        }
    }
}
