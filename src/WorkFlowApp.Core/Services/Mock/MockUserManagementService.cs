using WorkFlowApp.Core.Constants;
using WorkFlowApp.Core.Models;
using WorkFlowApp.Core.Models.Enums;
using WorkFlowApp.Core.Services.Interfaces;

namespace WorkFlowApp.Core.Services.Mock;

public class MockUserManagementService : IUserManagementService
{
    private readonly MockUserDirectory _directory;

    public MockUserManagementService(MockUserDirectory directory)
    {
        _directory = directory;
    }

    public Task<IReadOnlyList<UserProfile>> GetAllUsersAsync()
        => Task.FromResult<IReadOnlyList<UserProfile>>(
            _directory.AllUsers.Where(u => !u.IsPendingApproval).ToList());

    public Task<IReadOnlyList<UserProfile>> GetPendingUsersAsync()
        => Task.FromResult<IReadOnlyList<UserProfile>>(
            _directory.AllUsers.Where(u => u.IsPendingApproval).ToList());

    public Task InviteUserAsync(string email)
    {
        _directory.UsersByEmail[email] = new UserProfile
        {
            Id       = Guid.NewGuid(),
            FullName = email.Split('@')[0],
            Email    = email,
            Role     = UserRole.Inspector,
            IsActive = true,
        };
        return Task.CompletedTask;
    }

    public Task ChangeRoleAsync(Guid userId, string newRole)
    {
        var user = _directory.AllUsers.FirstOrDefault(u => u.Id == userId);
        if (user is null || !Enum.TryParse<UserRole>(newRole, out var role))
            return Task.CompletedTask;

        if (role == UserRole.SuperAdmin && user.Role != UserRole.SuperAdmin
            && _directory.CountByRole(UserRole.SuperAdmin) >= AppConstants.MaxSuperAdmins)
        {
            throw new InvalidOperationException(
                $"Cannot have more than {AppConstants.MaxSuperAdmins} Super Admins.");
        }

        user.Role = role;
        return Task.CompletedTask;
    }

    public Task DeactivateUserAsync(Guid userId)
    {
        var user = _directory.AllUsers.FirstOrDefault(u => u.Id == userId);
        if (user is not null) user.IsActive = false;
        return Task.CompletedTask;
    }

    public Task ReactivateUserAsync(Guid userId)
    {
        var user = _directory.AllUsers.FirstOrDefault(u => u.Id == userId);
        if (user is not null) user.IsActive = true;
        return Task.CompletedTask;
    }

    public Task ApproveUserAsync(Guid userId)
    {
        var user = _directory.AllUsers.FirstOrDefault(u => u.Id == userId);
        if (user is null) return Task.CompletedTask;

        // RequestedRole is already restricted to Admin/Inspector/Viewer at sign-up
        // (see MockAuthService.SignUpAsync), so no SuperAdmin cap check is needed here.
        user.Role = user.RequestedRole;
        user.ApprovalStatus = ApprovalStatus.Approved;
        user.ApprovedAt = DateTime.UtcNow;
        user.IsActive = true;
        return Task.CompletedTask;
    }

    public Task RejectUserAsync(Guid userId)
    {
        var user = _directory.AllUsers.FirstOrDefault(u => u.Id == userId);
        if (user is not null) _directory.UsersByEmail.Remove(user.Email);
        return Task.CompletedTask;
    }
}
