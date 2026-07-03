namespace WorkFlowApp.Core.Models.Enums;

/// <summary>
/// Matches the PostgreSQL CHECK constraint on profiles.approval_status.
/// </summary>
public enum ApprovalStatus
{
    Pending,
    Approved,
    Rejected,
}
