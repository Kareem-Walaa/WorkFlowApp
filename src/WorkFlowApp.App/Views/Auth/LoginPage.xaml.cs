using WorkFlowApp.Core.Constants;
using WorkFlowApp.Core.Services.Interfaces;
using WorkFlowApp.Core.ViewModels.Auth;

namespace WorkFlowApp.App.Views.Auth;

public partial class LoginPage : ContentPage
{
    private readonly LoginViewModel _vm;
    private readonly IAuthService   _authService;

    public LoginPage(LoginViewModel viewModel, IAuthService authService)
    {
        InitializeComponent();
        _vm          = viewModel;
        _authService = authService;
        BindingContext = viewModel;

        viewModel.LoginSucceeded += OnLoginSucceeded;
    }

    private async void OnLoginSucceeded(object? sender, EventArgs e)
    {
        // Apply Admin tab visibility based on the logged-in user's role
        var user = await _authService.GetCurrentUserAsync();
        if (Shell.Current is AppShell appShell)
            appShell.ApplyRoleVisibility(user?.IsAdmin ?? false);

        await Shell.Current.GoToAsync(NavigationRoutes.InspectionList);
    }

    private async void OnSignUpTapped(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(NavigationRoutes.SignUp);
    }
}
