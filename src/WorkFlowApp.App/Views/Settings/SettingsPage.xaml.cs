using WorkFlowApp.Core.Constants;
using WorkFlowApp.Core.ViewModels.Settings;

namespace WorkFlowApp.App.Views.Settings;

public partial class SettingsPage : ContentPage
{
    private readonly SettingsViewModel _vm;

    public SettingsPage(SettingsViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        BindingContext = vm;

        _vm.SignedOut += async (_, _) =>
        {
            await Shell.Current.GoToAsync(NavigationRoutes.Login);
        };

        _vm.ThemeChanged += (_, theme) =>
        {
            Application.Current!.UserAppTheme = theme switch
            {
                "light" => AppTheme.Light,
                "dark"  => AppTheme.Dark,
                _       => AppTheme.Unspecified,
            };
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.InitializeAsync();
    }
}
