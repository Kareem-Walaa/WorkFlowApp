using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WorkFlowApp.Core.Services.Interfaces;
using WorkFlowApp.Core.Services.Localization;
using WorkFlowApp.Core.ViewModels.Base;

namespace WorkFlowApp.Core.ViewModels.Auth;

public partial class LoginViewModel : BaseViewModel
{
    private readonly IAuthService _authService;

    public LoginViewModel(IAuthService authService)
    {
        _authService = authService;
        BindTitle("Login_SignIn");
    }

    // ─── Form Fields ──────────────────────────────────────────────────────
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SignInCommand))]
    private string _email = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SignInCommand))]
    private string _password = string.Empty;

    [ObservableProperty]
    private bool _isPasswordVisible;

    // ─── Commands ─────────────────────────────────────────────────────────

    private bool CanSignIn =>
        !string.IsNullOrWhiteSpace(Email) &&
        !string.IsNullOrWhiteSpace(Password) &&
        !IsBusy;

    /// <summary>Raised after successful login. The View layer handles navigation.</summary>
    public event EventHandler? LoginSucceeded;

    [RelayCommand(CanExecute = nameof(CanSignIn))]
    private async Task SignInAsync()
    {
        await RunSafeAsync(async () =>
        {
            var result = await _authService.SignInAsync(Email.Trim(), Password);
            switch (result)
            {
                case SignInResult.Success:
                    SuccessMessage = LocalizationResourceManager.Instance["Login_Success"];
                    LoginSucceeded?.Invoke(this, EventArgs.Empty);
                    break;
                case SignInResult.PendingApproval:
                    ErrorMessage = LocalizationResourceManager.Instance["Login_PendingApproval"];
                    break;
                default:
                    ErrorMessage = LocalizationResourceManager.Instance["Login_InvalidCredentials"];
                    break;
            }
        }, "Signing in...");
    }

    [RelayCommand]
    private void TogglePasswordVisibility()
        => IsPasswordVisible = !IsPasswordVisible;
}
