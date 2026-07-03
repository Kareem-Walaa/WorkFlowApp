using WorkFlowApp.Core.Models;
using WorkFlowApp.Core.Models.Enums;

namespace WorkFlowApp.Core.Services.Mock;

/// <summary>
/// Shared in-memory user store backing both MockAuthService and
/// MockUserManagementService, so sign-ups, approvals, and role changes are
/// consistent across the two. Registered as a singleton. A real Supabase
/// backend has no equivalent — both services would just query the same
/// `profiles` table directly.
/// </summary>
public class MockUserDirectory
{
    public Dictionary<string, UserProfile> UsersByEmail { get; } = new(StringComparer.OrdinalIgnoreCase)
    {
        ["super@test.com"] = new UserProfile
        {
            Id       = Guid.Parse("00000000-0000-0000-0000-000000000000"),
            FullName = "Super Admin",
            Email    = "super@test.com",
            Role     = UserRole.SuperAdmin,
            IsActive = true,
        },
        ["admin@test.com"] = new UserProfile
        {
            Id       = Guid.Parse("00000000-0000-0000-0000-000000000001"),
            FullName = "Admin User",
            Email    = "admin@test.com",
            Role     = UserRole.Admin,
            IsActive = true,
        },
        ["inspector@test.com"] = new UserProfile
        {
            Id       = Guid.Parse("00000000-0000-0000-0000-000000000002"),
            FullName = "Ahmed Al-Rashid",
            Email    = "inspector@test.com",
            Role     = UserRole.Inspector,
            IsActive = true,
        },
        ["viewer@test.com"] = new UserProfile
        {
            Id       = Guid.Parse("00000000-0000-0000-0000-000000000003"),
            FullName = "View Only User",
            Email    = "viewer@test.com",
            Role     = UserRole.Viewer,
            IsActive = true,
        },
    };

    public IEnumerable<UserProfile> AllUsers => UsersByEmail.Values;

    public int CountByRole(UserRole role) => UsersByEmail.Values.Count(u => u.Role == role);
}
