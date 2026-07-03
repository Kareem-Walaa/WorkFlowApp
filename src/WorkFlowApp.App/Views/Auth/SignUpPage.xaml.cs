using WorkFlowApp.Core.ViewModels.Auth;

namespace WorkFlowApp.App.Views.Auth;

public partial class SignUpPage : ContentPage
{
    private readonly SignUpViewModel _vm;

    public SignUpPage(SignUpViewModel viewModel)
    {
        InitializeComponent();
        _vm = viewModel;
        BindingContext = viewModel;

        viewModel.SignUpSubmitted += OnSignUpSubmitted;
    }

    private async void OnSignUpSubmitted(object? sender, EventArgs e)
    {
        // Account is pending SuperAdmin approval — not signed in yet.
        // Give the success message a moment to be seen, then return to Login.
        await Task.Delay(1500);
        await Shell.Current.GoToAsync("..");
    }

    private async void OnSignInTapped(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }
}
