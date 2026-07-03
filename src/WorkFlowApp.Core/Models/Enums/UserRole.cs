namespace WorkFlowApp.Core.Models.Enums;

/// <summary>
/// Application roles. Matches the PostgreSQL CHECK constraint on profiles.role.
/// </summary>
public enum UserRole
{
    /// <summary>
    /// Highest access tier. Approves/rejects pending sign-ups, can promote users
    /// to Admin. Capped at <see cref="Constants.AppConstants.MaxSuperAdmins"/>
    /// accounts system-wide. Never selectable at sign-up — only granted by an
    /// existing Super Admin.
    /// </summary>
    SuperAdmin,

    /// <summary>Full access. Can generate documents, manage users, view all data.</summary>
    Admin,

    /// <summary>Can log new inspection requests. Can track own submissions.</summary>
    Inspector,

    /// <summary>Read-only access. Can browse completed requests and dashboards.</summary>
    Viewer
}
