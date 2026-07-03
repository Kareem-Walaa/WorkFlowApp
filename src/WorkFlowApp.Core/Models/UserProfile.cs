using Newtonsoft.Json;
using WorkFlowApp.Core.Models.Enums;
using WorkFlowApp.Core.Services.Supabase;

namespace WorkFlowApp.Core.Models;

/// <summary>
/// Extends Supabase Auth users with application role and profile data.
/// Maps to the <c>profiles</c> PostgreSQL table.
/// </summary>
[SQLite.Table("profiles")]
[Postgrest.Attributes.Table("profiles")]
public class UserProfile : Postgrest.Models.BaseModel
{
    /// <summary>Matches the Supabase Auth user UUID.</summary>
    [SQLite.PrimaryKey]
    [Postgrest.Attributes.PrimaryKey("id", false)]
    public Guid Id { get; set; }

    [SQLite.NotNull]
    [Postgrest.Attributes.Column("full_name")]
    public string FullName { get; set; } = string.Empty;

    [SQLite.NotNull]
    [Postgrest.Attributes.Column("email")]
    public string Email { get; set; } = string.Empty;

    /// <summary>Currently granted role. Only meaningful once ApprovalStatus is Approved.</summary>
    [SQLite.NotNull]
    [Postgrest.Attributes.Column("role")]
    [JsonConverter(typeof(SnakeCaseEnumConverter<UserRole>))]
    public UserRole Role { get; set; } = UserRole.Inspector;

    /// <summary>Role requested at sign-up. SuperAdmin excluded — never requestable.</summary>
    [SQLite.NotNull]
    [Postgrest.Attributes.Column("requested_role")]
    [JsonConverter(typeof(SnakeCaseEnumConverter<UserRole>))]
    public UserRole RequestedRole { get; set; } = UserRole.Inspector;

    [SQLite.NotNull]
    [Postgrest.Attributes.Column("approval_status")]
    [JsonConverter(typeof(SnakeCaseEnumConverter<ApprovalStatus>))]
    public ApprovalStatus ApprovalStatus { get; set; } = ApprovalStatus.Pending;

    [Postgrest.Attributes.Column("approved_by")]
    public Guid? ApprovedBy { get; set; }

    [Postgrest.Attributes.Column("approved_at")]
    public DateTime? ApprovedAt { get; set; }

    [Postgrest.Attributes.Column("rejected_by")]
    public Guid? RejectedBy { get; set; }

    [Postgrest.Attributes.Column("rejected_at")]
    public DateTime? RejectedAt { get; set; }

    [Postgrest.Attributes.Column("rejection_reason")]
    public string? RejectionReason { get; set; }

    [Postgrest.Attributes.Column("phone")]
    public string? Phone { get; set; }

    [Postgrest.Attributes.Column("is_active")]
    public bool IsActive { get; set; } = true;

    [SQLite.Ignore]
    [Postgrest.Attributes.Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [SQLite.Ignore]
    [Postgrest.Attributes.Column("updated_at")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // ─── Computed helpers (not persisted — no Postgrest [Column], so Postgrest ignores them) ──
    [SQLite.Ignore]
    public bool IsPendingApproval => ApprovalStatus == ApprovalStatus.Pending;

    [SQLite.Ignore]
    public bool IsSuperAdmin => Role == UserRole.SuperAdmin;

    [SQLite.Ignore]
    public bool IsAdmin => Role is UserRole.SuperAdmin or UserRole.Admin;

    [SQLite.Ignore]
    public bool CanSubmitRequests => Role is UserRole.SuperAdmin or UserRole.Admin or UserRole.Inspector;

    [SQLite.Ignore]
    public bool CanGenerateDocuments => Role is UserRole.SuperAdmin or UserRole.Admin;

    [SQLite.Ignore]
    public bool CanApproveUsers => Role == UserRole.SuperAdmin;
}
