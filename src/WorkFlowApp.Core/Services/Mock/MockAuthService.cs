using WorkFlowApp.Core.Constants;
using WorkFlowApp.Core.Models;
using WorkFlowApp.Core.Models.Enums;
using WorkFlowApp.Core.Services.Interfaces;

namespace WorkFlowApp.Core.Services.Mock;

/// <summary>In-memory auth service for Phase 4 development / DEBUG builds.</summary>
public class MockAuthService : IAuthService
{
    private readonly MockUserDirectory _directory;
    private UserProfile? _current;

    public MockAuthService(MockUserDirectory directory)
    {
        _directory = directory;
    }

    public event EventHandler<UserProfile?>? AuthStateChanged;

    public Task<SignInResult> SignInAsync(string email, string password)
    {
        if (!_directory.UsersByEmail.TryGetValue(email, out var profile))
        {
            return Task.FromResult(SignInResult.InvalidCredentials);
        }

        if (profile.IsPendingApproval)
        {
            return Task.FromResult(SignInResult.PendingApproval);
        }

        _current = profile;
        AuthStateChanged?.Invoke(this, _current);
        return Task.FromResult(SignInResult.Success);
    }

    public Task<AuthResult> SignUpAsync(string fullName, string email, string password, UserRole requestedRole)
    {
        if (_directory.UsersByEmail.ContainsKey(email))
        {
            return Task.FromResult(AuthResult.EmailAlreadyExists);
        }

        // SuperAdmin is never selectable at sign-up; treat any attempt as Admin
        // (still subject to SuperAdmin approval).
        var role = requestedRole == UserRole.SuperAdmin ? UserRole.Admin : requestedRole;

        var profile = new UserProfile
        {
            Id             = Guid.NewGuid(),
            FullName       = fullName,
            Email          = email,
            Role           = UserRole.Inspector, // granted role stays default until approved
            RequestedRole  = role,
            IsActive       = false,
            ApprovalStatus = ApprovalStatus.Pending,
        };

        _directory.UsersByEmail[email] = profile;
        return Task.FromResult(AuthResult.PendingApproval);
    }

    public Task SignOutAsync()
    {
        _current = null;
        AuthStateChanged?.Invoke(this, null);
        return Task.CompletedTask;
    }

    public Task<UserProfile?> GetCurrentUserAsync()   => Task.FromResult(_current);
    public Task<bool> IsAuthenticatedAsync()           => Task.FromResult(_current is not null);
    public Task PersistSessionAsync()                  => Task.CompletedTask;
    public Task RestoreSessionAsync()                  => Task.CompletedTask;
}
