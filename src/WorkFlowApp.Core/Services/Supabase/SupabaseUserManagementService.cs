using SupabaseClient = global::Supabase.Client;
using WorkFlowApp.Core.Models;
using WorkFlowApp.Core.Models.Enums;
using WorkFlowApp.Core.Services.Interfaces;

namespace WorkFlowApp.Core.Services.Supabase;

public class SupabaseUserManagementService : IUserManagementService
{
    private readonly SupabaseClient _client;

    public SupabaseUserManagementService(SupabaseClient client)
    {
        _client = client;
    }

    public async Task<IReadOnlyList<UserProfile>> GetAllUsersAsync()
    {
        var response = await _client.From<UserProfile>()
            .Where(p => p.ApprovalStatus == ApprovalStatus.Approved)
            .Order(p => p.CreatedAt, Postgrest.Constants.Ordering.Descending)
            .Get();
        return response.Models;
    }

    public async Task<IReadOnlyList<UserProfile>> GetPendingUsersAsync()
    {
        var response = await _client.From<UserProfile>()
            .Where(p => p.ApprovalStatus == ApprovalStatus.Pending)
            .Order(p => p.CreatedAt, Postgrest.Constants.Ordering.Ascending)
            .Get();
        return response.Models;
    }

    public Task InviteUserAsync(string email)
        => throw new NotSupportedException(
            "Admin-invite-by-email requires a server-side component (e.g. a Supabase " +
            "Edge Function using the service-role key), which does not exist yet. " +
            "The service-role key must never be embedded in this client app. " +
            "Use the self-signup + SuperAdmin approval flow instead.");

    public async Task ChangeRoleAsync(Guid userId, string newRole)
    {
        if (!Enum.TryParse<UserRole>(newRole, ignoreCase: true, out var role))
            return;

        // RLS + the profiles_protect_privileges/enforce_superadmin_limit triggers
        // enforce SuperAdmin-only + the 2-SuperAdmin cap server-side; this call
        // will fail server-side if either is violated.
        await _client.From<UserProfile>()
            .Where(p => p.Id == userId)
            .Set(p => p.Role!, role)
            .Update();
    }

    public async Task DeactivateUserAsync(Guid userId)
    {
        await _client.From<UserProfile>()
            .Where(p => p.Id == userId)
            .Set(p => p.IsActive!, false)
            .Update();
    }

    public async Task ReactivateUserAsync(Guid userId)
    {
        await _client.From<UserProfile>()
            .Where(p => p.Id == userId)
            .Set(p => p.IsActive!, true)
            .Update();
    }

    public async Task ApproveUserAsync(Guid userId)
    {
        var user = await _client.From<UserProfile>().Where(p => p.Id == userId).Single()
            ?? throw new InvalidOperationException("User not found.");

        // The SuperAdmin cap is enforced server-side by the `enforce_superadmin_limit`
        // trigger and the RPC's own role validation — this call will throw (surfaced
        // as a Postgrest exception) if it would be violated.
        await _client.Rpc("approve_user_account", new Dictionary<string, object>
        {
            ["p_user_id"] = userId,
            ["p_granted_role"] = user.RequestedRole.ToString().ToLowerInvariant(),
        });
    }

    public async Task RejectUserAsync(Guid userId)
    {
        await _client.Rpc("reject_user_account", new Dictionary<string, object>
        {
            ["p_user_id"] = userId,
            ["p_reason"] = "Rejected by SuperAdmin",
        });
    }
}
