using Desktop.Controls;
using Desktop.Models;
using Desktop.Views.Pages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nefarius.ViGEm.Client.Targets.Xbox360;
using System.Collections.ObjectModel;
using System.Windows.Data;
using System.Windows.Media;
using Wpf.Ui;
using Wpf.Ui.Abstractions.Controls;
using Wpf.Ui.Controls;

namespace Desktop.ViewModels.Pages
{
    public partial class ProfilesViewModel : ObservableObject, INavigationAware
    {
        [ObservableProperty]
        public partial ObservableCollection<ProfileDefinition> ObservableProfiles { get; private set; } = [new("Hello", 1920, 1080)
        {
            Buttons = [ new() {
                        KeyCode = Xbox360Button.A,
                        Transform = new() { Height = 100, Width = 100, X = 0, Y = 0 },
                        Properties = new() { BorderColor = Color.FromRgb(255, 0, 0), FilledColor = Color.FromRgb(0, 255, 0) },
                    } ]
        }];

        [ObservableProperty]
        public partial ProfileDefinition? CreateProfilePreview { get; set; }

        private readonly INavigationService _navigationService;
        private readonly IDbContextFactory<StoreContext> _store;

        public ProfilesViewModel(IDbContextFactory<StoreContext> store, INavigationService navigationService)
        {
            _navigationService = navigationService;
            _store = store;
        }

        private readonly IContentDialogService _contentDialogService = App.Services.GetRequiredService<IContentDialogService>();

        [RelayCommand]
        private async Task OnCreateDialog()
        {
            CreateProfilePreview = new("Unnamed profile", 2340, 1080);

            var dialog = new CustomProfileDialog(_contentDialogService.GetDialogHostEx());
            dialog.SetBinding(CustomProfileDialog.ProfileProperty, new Binding
            {
                Source = CreateProfilePreview,
                Mode = BindingMode.OneWay,
            });

            var result = await dialog.ShowAsync();

            if (result != ContentDialogResult.Primary)
                return;

            var dbContext = await _store.CreateDbContextAsync();
            await dbContext.Profiles.AddAsync(CreateProfilePreview);
            await dbContext.SaveChangesAsync();

            ProfileEditorViewModel profileEditorViewModel = new()
            {
                Profile = CreateProfilePreview,
            };

            _navigationService.NavigateWithHierarchy(typeof(ProfileEditorPage), profileEditorViewModel);
        }

        [RelayCommand]
        private void OnEditProfile(ProfileDefinition? profile)
        {
            if (profile is null)
                return;

            ProfileEditorViewModel profileEditorViewModel = new()
            {
                Profile = profile,
            };

            _navigationService.NavigateWithHierarchy(typeof(ProfileEditorPage), profileEditorViewModel);
        }

        [RelayCommand]
        private async Task OnDeleteProfile(ProfileDefinition? profile)
        {
            if (profile is null)
                return;

            var dbContext = await _store.CreateDbContextAsync();
            dbContext.Profiles.Remove(profile);
            await dbContext.SaveChangesAsync();

            await PopulateProfiles();
        }

        private async Task PopulateProfiles()
        {
            await Application.Current.Dispatcher.InvokeAsync(ObservableProfiles.Clear);

            var dbContext = await _store.CreateDbContextAsync();
            await Application.Current.Dispatcher.InvokeAsync(async () =>
            {
                foreach (var profile in await dbContext.Profiles.AsNoTracking().ToListAsync())
                {
                    ObservableProfiles.Add(profile);
                }
            });
        }

        public async Task OnNavigatedToAsync() => await PopulateProfiles();

        public Task OnNavigatedFromAsync() => Task.CompletedTask;
    }
}
