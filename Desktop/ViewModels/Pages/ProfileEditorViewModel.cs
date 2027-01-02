using Desktop.Controls;
using Desktop.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nefarius.ViGEm.Client.Targets.Xbox360;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using Wpf.Ui.Abstractions.Controls;

namespace Desktop.ViewModels.Pages
{
    public partial class ProfileEditorViewModel : ObservableObject, INavigationAware
    {
        [ObservableProperty]
        public partial Cursor EditorCursor { get; set; } = Cursors.Arrow;

        [ObservableProperty]
        public partial double Scale { get; set; } = 1;

        [ObservableProperty]
        public partial double OffsetX { get; set; } = 0;

        [ObservableProperty]
        public partial double OffsetY { get; set; } = 0;

        [ObservableProperty]
        public partial Nullable<AdornerDetails> ActiveAdorner { get; set; }

        [ObservableProperty]
        public partial bool IsPropertiesOpen { get; set; } = false;

        partial void OnActiveAdornerChanged(Nullable<AdornerDetails> value) => IsPropertiesOpen = value.HasValue;

        [ObservableProperty]
        public partial bool IsRenameOpen { get; set; } = false;

        [ObservableProperty]
        public partial bool IsDimensionOpen { get; set; } = false;

        [ObservableProperty]
        public partial bool IsActivationOpen { get; set; } = false;

        [ObservableProperty]
        public partial bool IsLivePreviewOpen { get; set; } = false;

        [ObservableProperty]
        public partial object? PendingAdd { get; private set; }

        [ObservableProperty]
        public partial ProfileDefinition? Profile { get; set; }

        private Cursor _defaultCursor = Cursors.Arrow;
        private Grid? _editorGrid;
        private AdornerLayer? _editorAdorner;
        private Point _lastPointer;
        private bool _panning = false;
        private readonly IDbContextFactory<StoreContext> _store;

        public ProfileEditorViewModel()
        {
            _store = App.Services.GetRequiredService<IDbContextFactory<StoreContext>>();
        }

        public Task OnNavigatedToAsync() => Task.CompletedTask;

        public async Task OnNavigatedFromAsync()
        {
            if (Profile is null)
                return;

            var dbContext = await _store.CreateDbContextAsync();
            dbContext.Profiles.Update(Profile);
            await dbContext.SaveChangesAsync();
        }

        public void SupplyEditorGrid(Grid editorGrid)
        {
            _editorGrid = editorGrid;
            _editorAdorner = AdornerLayer.GetAdornerLayer(editorGrid);
        }

        partial void OnPendingAddChanging(object? value)
        {
            if (value is not null)
            {
                _defaultCursor = Cursors.Cross;
                EditorCursor = Cursors.Cross;
            }
            else
            {
                _defaultCursor = Cursors.Arrow;
                EditorCursor = Cursors.Arrow;
            }
        }

        [RelayCommand]
        private void AddKeyAction(object keyCode)
        {
            if (keyCode is Xbox360Button button)
                PendingAdd = new ButtonDefinition() { KeyCode = button };
            if (keyCode is Xbox360Slider trigger)
                PendingAdd = new TriggerDefinition() { KeyCode = trigger };
            if (keyCode is byte joystick)
                PendingAdd = new JoystickDefinition() { KeyCode = joystick };
        }

        [RelayCommand]
        private void PromptSelectPrograms()
        {
            using System.Windows.Forms.OpenFileDialog dialog = new();
            dialog.Title = "Select activation executables";
            dialog.Multiselect = true;
            dialog.Filter = "Executable Files (*.exe)|*.exe";
            dialog.FilterIndex = 1;
            dialog.RestoreDirectory = true;

            if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK)
                return;

            foreach (string path in dialog.FileNames)
            {
                Profile?.ActivationPrograms.Add(path);
            }
        }

        [RelayCommand]
        private void ScrollWheelAction(MouseWheelEventArgs ev)
        {
            var ctrl = Keyboard.IsKeyDown(Key.LeftCtrl);
            var shift = Keyboard.IsKeyDown(Key.LeftShift);

            if (ctrl && shift)
                return;

            if (Keyboard.IsKeyDown(Key.LeftCtrl))
            {
                double nextScale = Math.Clamp(Scale + (ev.Delta > 0 ? 0.2 : -0.2), 0.8, 10);
                double factor = nextScale / Scale;

                var pointer = ev.GetPosition(_editorGrid);
                OffsetX = pointer.X - (pointer.X - OffsetX) * factor;
                OffsetY = pointer.Y - (pointer.Y - OffsetY) * factor;
                Scale = nextScale;

                _editorAdorner?.Update();

                return;
            }

            double change = ev.Delta > 0 ? 32 : -32;

            if (Keyboard.IsKeyDown(Key.LeftShift))
            {
                OffsetX += change;
                _editorAdorner?.Update();
                return;
            }

            OffsetY += change;
            _editorAdorner?.Update();
        }

        [RelayCommand]
        private void MouseDownAction(MouseButtonEventArgs ev)
        {
            if (ev.ChangedButton != MouseButton.Middle)
                return;

            EditorCursor = Cursors.SizeAll;
            Mouse.Capture(_editorGrid, CaptureMode.SubTree);

            _lastPointer = ev.GetPosition(_editorGrid);
            _panning = true;
        }

        [RelayCommand]
        private void MouseMoveAction(MouseEventArgs ev)
        {
            if (!_panning) return;

            var pointer = ev.GetPosition(_editorGrid);
            OffsetX += pointer.X - _lastPointer.X;
            OffsetY += pointer.Y - _lastPointer.Y;
            _lastPointer = pointer;

            _editorAdorner?.Update();
        }

        [RelayCommand]
        private void MouseUpAction(MouseButtonEventArgs ev)
        {
            if (ev.ChangedButton == MouseButton.Middle)
            {
                EditorCursor = _defaultCursor;
                _editorGrid?.ReleaseMouseCapture();

                _panning = false;
            }

            if (Profile is null || _editorGrid is null)
                return;

            if (PendingAdd is not null && ev.ChangedButton == MouseButton.Left)
            {
                var small = Math.Min(Profile.Width, Profile.Height);
                var layout = FindChild<ProfileLayout>(_editorGrid);

                if (layout is null)
                    return;

                var pointer = ev.GetPosition(layout);

                if (PendingAdd is ButtonDefinition button)
                {
                    button.Transform = Helpers.Transform.SquareAtPoint(pointer, small * 0.1 / 4 * 4);
                    Profile.Buttons.Add(button);
                }

                if (PendingAdd is TriggerDefinition trigger)
                {
                    trigger.Transform = Helpers.Transform.SquareAtPoint(pointer, small * 0.1 / 4 * 4);
                    Profile.Triggers.Add(trigger);
                }

                if (PendingAdd is JoystickDefinition joystick)
                {
                    joystick.Transform = Helpers.Transform.SquareAtPoint(pointer, small * 0.5 / 4 * 4);
                    Profile.Joysticks.Add(joystick);
                }

                PendingAdd = null;
            }
        }

        [RelayCommand]
        private void RenamePanel()
        {
            bool tmp = IsRenameOpen;
            ResetSidePanels();
            IsRenameOpen = !tmp;
        }

        [RelayCommand]
        private void DimensionPanel()
        {
            bool tmp = IsDimensionOpen;
            ResetSidePanels();
            IsDimensionOpen = !tmp;
        }

        [RelayCommand]
        private void ActivationPanel()
        {
            bool tmp = IsActivationOpen;
            ResetSidePanels();
            IsActivationOpen = !tmp;
        }

        [RelayCommand]
        private void LivePreviewPanel()
        {
            bool tmp = IsLivePreviewOpen;
            ResetSidePanels();
            IsLivePreviewOpen = !tmp;
        }

        public void ResetSidePanels()
        {
            IsRenameOpen = false;
            IsDimensionOpen = false;
            IsActivationOpen = false;
            IsLivePreviewOpen = false;
        }

        public void ResetEditor()
        {
            PendingAdd = null;
            Scale = 1;
            OffsetX = 0;
            OffsetY = 0;
            ResetSidePanels();
        }

        private static T? FindChild<T>(DependencyObject parent) where T : DependencyObject
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is T match) return match;

                var nested = FindChild<T>(child);
                if (nested != null) return nested;
            }
            return null;
        }
    }
}
