using WorkFlowApp.Core.Models;

namespace WorkFlowApp.Core.Services.Interfaces;

/// <summary>
/// User management operations (Admin only).
/// Implemented by MockUserManagementService (Phase 4) and SupabaseUserManagementService (Phase 6).
/// </summary>
public interface IUserManagementService
{
    Task<IReadOnlyList<UserProfile>> GetAllUsersAsync();
    Task<IReadOnlyList<UserProfile>> GetPendingUsersAsync();
    Task InviteUserAsync(string email);
    Task ChangeRoleAsync(Guid userId, string newRole);
    Task DeactivateUserAsync(Guid userId);
    Task ReactivateUserAsync(Guid userId);

    /// <summary>Approves a pending sign-up, activating the account with its requested role. SuperAdmin only.</summary>
    /// <exception cref="InvalidOperationException">Thrown if approving would exceed the SuperAdmin cap.</exception>
    Task ApproveUserAsync(Guid userId);

    /// <summary>Rejects and removes a pending sign-up. SuperAdmin only.</summary>
    Task RejectUserAsync(Guid userId);
}
