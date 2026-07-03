using SupabaseClient = global::Supabase.Client;
using GotrueSession = global::Supabase.Gotrue.Session;
using GotrueSignUpOptions = global::Supabase.Gotrue.SignUpOptions;
using GotrueException = global::Supabase.Gotrue.Exceptions.GotrueException;
using WorkFlowApp.Core.Models;
using WorkFlowApp.Core.Models.Enums;
using WorkFlowApp.Core.Services.Interfaces;

namespace WorkFlowApp.Core.Services.Supabase;

/// <summary>
/// Real Supabase Auth implementation. Every sign-up creates a `profiles` row via the
/// `handle_new_user()` DB trigger with approval_status = 'pending'; sign-in is blocked
/// until a SuperAdmin approves the account (enforced both here and by RLS).
/// </summary>
public class SupabaseAuthService : IAuthService
{
    private readonly SupabaseClient _client;
    private UserProfile? _current;

    public SupabaseAuthService(SupabaseClient client)
    {
        _client = client;
    }

    public event EventHandler<UserProfile?>? AuthStateChanged;

    public async Task<SignInResult> SignInAsync(string email, string password)
    {
        GotrueSession? session;
        try
        {
            session = await _client.Auth.SignInWithPassword(email, password);
        }
        catch (GotrueException)
        {
            return SignInResult.InvalidCredentials;
        }

        if (session?.User is null)
        {
            return SignInResult.InvalidCredentials;
        }

        var profile = await FetchProfileAsync(Guid.Parse(session.User.Id!));
        if (profile is null)
        {
            return SignInResult.InvalidCredentials;
        }

        if (profile.ApprovalStatus != ApprovalStatus.Approved)
        {
            await _client.Auth.SignOut();
            return SignInResult.PendingApproval;
        }

        _current = profile;
        AuthStateChanged?.Invoke(this, _current);
        return SignInResult.Success;
    }

    public async Task<AuthResult> SignUpAsync(string fullName, string email, string password, UserRole requestedRole)
    {
        // SuperAdmin is never selectable at sign-up; the DB trigger's requested_role
        // CHECK constraint also excludes it, so guard here too.
        var role = requestedRole == UserRole.SuperAdmin ? UserRole.Admin : requestedRole;

        GotrueSession? session;
        try
        {
            session = await _client.Auth.SignUp(email, password, new GotrueSignUpOptions
            {
                Data = new Dictionary<string, object>
                {
                    ["full_name"] = fullName,
                    ["requested_role"] = role.ToString().ToLowerInvariant(),
                },
            });
        }
        catch (GotrueException ex) when (ex.Message.Contains("already registered", StringComparison.OrdinalIgnoreCase))
        {
            return AuthResult.EmailAlreadyExists;
        }
        catch (GotrueException)
        {
            return AuthResult.Failed;
        }

        if (session is null)
        {
            return AuthResult.Failed;
        }

        // A fresh sign-up is pending approval — the DB trigger creates the profile row
        // with approval_status = 'pending', so no session should be usable yet.
        await _client.Auth.SignOut();
        return AuthResult.PendingApproval;
    }

    public async Task SignOutAsync()
    {
        await _client.Auth.SignOut();
        _current = null;
        AuthStateChanged?.Invoke(this, null);
    }

    public Task<UserProfile?> GetCurrentUserAsync() => Task.FromResult(_current);

    public Task<bool> IsAuthenticatedAsync() => Task.FromResult(_current is not null);

    public Task PersistSessionAsync() => Task.CompletedTask; // Gotrue persists via its configured SessionHandler

    public async Task RestoreSessionAsync()
    {
        var session = _client.Auth.CurrentSession;
        if (session?.User is null) return;

        var profile = await FetchProfileAsync(Guid.Parse(session.User.Id!));
        if (profile is not null && profile.ApprovalStatus == ApprovalStatus.Approved)
        {
            _current = profile;
            AuthStateChanged?.Invoke(this, _current);
        }
    }

    private async Task<UserProfile?> FetchProfileAsync(Guid userId)
    {
        var response = await _client.From<UserProfile>()
            .Where(p => p.Id == userId)
            .Single();
        return response;
    }
}
