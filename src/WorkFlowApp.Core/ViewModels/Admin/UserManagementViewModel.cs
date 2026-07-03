using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WorkFlowApp.Core.Models;
using WorkFlowApp.Core.Services.Interfaces;
using WorkFlowApp.Core.Services.Localization;
using WorkFlowApp.Core.ViewModels.Base;

namespace WorkFlowApp.Core.ViewModels.Admin;

public partial class UserManagementViewModel : BaseViewModel
{
    private readonly IUserManagementService _userService;
    private readonly IAuthService _authService;

    public UserManagementViewModel(IUserManagementService userService, IAuthService authService)
    {
        _userService = userService;
        _authService = authService;
        BindTitle("Page_UserManagement");
    }

    public ObservableCollection<UserProfile> Users { get; } = new();
    public ObservableCollection<UserProfile> PendingUsers { get; } = new();

    [ObservableProperty] private string  _inviteEmail    = string.Empty;
    [ObservableProperty] private bool    _showInviteForm;
    [ObservableProperty] private string  _inviteEmailError = string.Empty;
    [ObservableProperty] private bool    _isSuperAdmin;

    [RelayCommand]
    private async Task LoadAsync()
    {
        await RunSafeAsync(async () =>
        {
            var currentUser = await _authService.GetCurrentUserAsync();
            IsSuperAdmin = currentUser?.IsSuperAdmin ?? false;

            var users = await _userService.GetAllUsersAsync();
            Users.Clear();
            foreach (var u in users) Users.Add(u);

            if (IsSuperAdmin)
            {
                var pending = await _userService.GetPendingUsersAsync();
                PendingUsers.Clear();
                foreach (var u in pending) PendingUsers.Add(u);
            }
        }, "Loading users...");
    }

    [RelayCommand]
    private void ToggleInviteForm() => ShowInviteForm = !ShowInviteForm;

    private bool CanInvite => !string.IsNullOrWhiteSpace(InviteEmail) && !IsBusy;

    [RelayCommand(CanExecute = nameof(CanInvite))]
    private async Task InviteAsync()
    {
        InviteEmailError = string.Empty;
        if (!InviteEmail.Contains('@'))
        {
            InviteEmailError = "Enter a valid email address.";
            return;
        }

        await RunSafeAsync(async () =>
        {
            await _userService.InviteUserAsync(InviteEmail.Trim());
            SuccessMessage = $"Invitation sent to {InviteEmail}.";
            InviteEmail   = string.Empty;
            ShowInviteForm = false;
            await LoadAsync();
        }, "Sending invitation...");
    }

    [RelayCommand]
    private async Task ChangeRoleAsync((Guid userId, string newRole) args)
    {
        await RunSafeAsync(async () =>
        {
            await _userService.ChangeRoleAsync(args.userId, args.newRole);
            await LoadAsync();
        }, "Updating role...");
    }

    [RelayCommand]
    private async Task DeactivateAsync(Guid userId)
    {
        await RunSafeAsync(async () =>
        {
            await _userService.DeactivateUserAsync(userId);
            await LoadAsync();
        }, "Deactivating user...");
    }

    [RelayCommand]
    private async Task ReactivateAsync(Guid userId)
    {
        await RunSafeAsync(async () =>
        {
            await _userService.ReactivateUserAsync(userId);
            await LoadAsync();
        }, "Reactivating user...");
    }

    [RelayCommand]
    private async Task ApproveAsync(Guid userId)
    {
        await RunSafeAsync(async () =>
        {
            try
            {
                await _userService.ApproveUserAsync(userId);
                await LoadAsync();
            }
            catch (InvalidOperationException)
            {
                ErrorMessage = LocalizationResourceManager.Instance["Users_SuperAdminCapReached"];
            }
        }, "Approving user...");
    }

    [RelayCommand]
    private async Task RejectAsync(Guid userId)
    {
        await RunSafeAsync(async () =>
        {
            await _userService.RejectUserAsync(userId);
            await LoadAsync();
        }, "Rejecting user...");
    }

    public override async Task InitializeAsync(object? parameter = null) => await LoadAsync();
}
