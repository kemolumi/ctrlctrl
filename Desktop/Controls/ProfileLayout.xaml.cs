using DependencyPropertyGenerator;
using Desktop.Helpers;
using Desktop.Models;
using StateManagement;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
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
        private readonly ConditionalWeakTable<FrameworkElement, ProfileAdorner> _elementAdorner = [];
        private (FrameworkElement Element, object Definition, ProfileAdorner Adorner)? _activeAdorner;
        private UndoService<ProfileDefinition?>? _undoer;
        private byte[] _profileCache = [];
        private bool _ignoreToken = false;

        private Grid? _layoutGrid;

        public ProfileLayout()
        {
            InitializeComponent();
        }

        partial void OnIsEditableChanged(bool newValue)
        {
            Debug.WriteLine($"S{newValue}");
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

        [RelayCommand]
        private void InitializeComponents()
        {
            if (!IsEditable)
                return;

            _undoer = new(
                (out state) =>
                {
                    if (_profileCache.Length == 0)
                        _profileCache = JsonSerializer.SerializeToUtf8Bytes(Profile);

                    state = JsonSerializer.Deserialize<ProfileDefinition>(_profileCache);
                },
                state =>
                {
                    if (Profile is null || state is null)
                        return;

                    var source = JsonSerializer.Deserialize<ProfileDefinition>(JsonSerializer.SerializeToUtf8Bytes(state));
                    if (source is null)
                        return;

                    DeepCopier.CopyInto(source, Profile);
                }
            );
            Profile?.PropertyChanged += RecordState;
            Profile?.Buttons.CollectionChanged += RecordState;
            Profile?.Triggers.CollectionChanged += RecordState;
            Profile?.Joysticks.CollectionChanged += RecordState;
        }

        [RelayCommand]
        private void TeardownComponents()
        {
            Profile?.PropertyChanged -= RecordState;
            Profile?.Buttons.CollectionChanged -= RecordState;
            Profile?.Triggers.CollectionChanged -= RecordState;
            Profile?.Joysticks.CollectionChanged -= RecordState;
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

            _layoutGrid ??= GetGridParent(source);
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
        private void LayoutFocus(MouseButtonEventArgs? ev)
        {
            if (!IsEditable)
                return;

            if (ev?.Source is not FrameworkElement source)
                return;

            source.Focus();

            _layoutGrid ??= GetGridParent(source);
            var layoutAdornerLayer = AdornerLayer.GetAdornerLayer(_layoutGrid);

            if (_activeAdorner is not null)
                layoutAdornerLayer.Remove(_activeAdorner.Value.Adorner);
        }

        private static Grid GetGridParent(DependencyObject element)
        {
            while (element is not Grid || (string)element.GetValue(NameProperty) != "LayoutGrid")
                element = VisualTreeHelper.GetParent(element);

            return (Grid)element;
        }
    }
}
