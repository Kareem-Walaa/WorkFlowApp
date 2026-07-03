using WorkFlowApp.Core.Models;
using WorkFlowApp.Core.Models.Enums;

namespace WorkFlowApp.Core.Services.Interfaces;

/// <summary>Outcome of a sign-up attempt.</summary>
public enum AuthResult
{
    /// <summary>Account created and signed in immediately (not currently used — every sign-up requires approval).</summary>
    Success,

    /// <summary>Account created but awaiting SuperAdmin approval before it can sign in.</summary>
    PendingApproval,

    EmailAlreadyExists,
    Failed,
}

/// <summary>Outcome of a sign-in attempt.</summary>
public enum SignInResult
{
    Success,
    InvalidCredentials,

    /// <summary>Account exists but is still awaiting SuperAdmin approval.</summary>
    PendingApproval,
}

/// <summary>
/// Authentication and session management.
/// Implemented by MockAuthService (Phase 4) and SupabaseAuthService (Phase 5).
/// </summary>
public interface IAuthService
{
    Task<SignInResult> SignInAsync(string email, string password);
    Task<AuthResult> SignUpAsync(string fullName, string email, string password, UserRole requestedRole);
    Task SignOutAsync();
    Task<UserProfile?> GetCurrentUserAsync();
    Task<bool> IsAuthenticatedAsync();
    Task PersistSessionAsync();
    Task RestoreSessionAsync();

    /// <summary>Fires when the authentication state changes.</summary>
    event EventHandler<UserProfile?> AuthStateChanged;
}
