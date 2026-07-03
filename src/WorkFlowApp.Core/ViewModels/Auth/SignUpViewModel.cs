using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WorkFlowApp.Core.Models.Enums;
using WorkFlowApp.Core.Services.Interfaces;
using WorkFlowApp.Core.Services.Localization;
using WorkFlowApp.Core.ViewModels.Base;

namespace WorkFlowApp.Core.ViewModels.Auth;

public partial class SignUpViewModel : BaseViewModel
{
    private readonly IAuthService _authService;

    public SignUpViewModel(IAuthService authService)
    {
        _authService = authService;
        BindTitle("Login_SignUp");
    }

    // ─── Form Fields ──────────────────────────────────────────────────────
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SignUpCommand))]
    private string _fullName = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SignUpCommand))]
    private string _email = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SignUpCommand))]
    private string _password = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SignUpCommand))]
    private string _confirmPassword = string.Empty;

    [ObservableProperty]
    private bool _isPasswordVisible;

    /// <summary>Requested account type. SuperAdmin is intentionally excluded — never selectable at sign-up.</summary>
    public IReadOnlyList<UserRole> AvailableRoles { get; } = [UserRole.Inspector, UserRole.Viewer, UserRole.Admin];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SignUpCommand))]
    private UserRole _selectedRole = UserRole.Inspector;

    // ─── Commands ─────────────────────────────────────────────────────────

    private bool CanSignUp =>
        !string.IsNullOrWhiteSpace(FullName) &&
        !string.IsNullOrWhiteSpace(Email) &&
        !string.IsNullOrWhiteSpace(Password) &&
        !string.IsNullOrWhiteSpace(ConfirmPassword) &&
        !IsBusy;

    /// <summary>Raised after a sign-up request is submitted and pending SuperAdmin approval.</summary>
    public event EventHandler? SignUpSubmitted;

    [RelayCommand(CanExecute = nameof(CanSignUp))]
    private async Task SignUpAsync()
    {
        if (Password != ConfirmPassword)
        {
            ErrorMessage = LocalizationResourceManager.Instance["SignUp_PasswordMismatch"];
            return;
        }

        if (Password.Length < 6)
        {
            ErrorMessage = LocalizationResourceManager.Instance["SignUp_PasswordTooShort"];
            return;
        }

        await RunSafeAsync(async () =>
        {
            var result = await _authService.SignUpAsync(FullName.Trim(), Email.Trim(), Password, SelectedRole);
            switch (result)
            {
                case AuthResult.PendingApproval:
                    SuccessMessage = LocalizationResourceManager.Instance["SignUp_PendingApproval"];
                    SignUpSubmitted?.Invoke(this, EventArgs.Empty);
                    break;
                case AuthResult.EmailAlreadyExists:
                    ErrorMessage = LocalizationResourceManager.Instance["SignUp_EmailExists"];
                    break;
                default:
                    ErrorMessage = LocalizationResourceManager.Instance["SignUp_Failed"];
                    break;
            }
        }, "Creating account...");
    }

    [RelayCommand]
    private void TogglePasswordVisibility()
        => IsPasswordVisible = !IsPasswordVisible;
}
