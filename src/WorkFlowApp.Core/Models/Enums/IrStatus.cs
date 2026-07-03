namespace WorkFlowApp.Core.Models.Enums;

/// <summary>
/// Lifecycle status of an Inspection Request.
/// Matches the PostgreSQL CHECK constraint on inspection_requests.status.
/// </summary>
public enum IrStatus
{
    /// <summary>Created locally (offline). IR number not yet assigned.</summary>
    Draft,

    /// <summary>Queued for upload. Awaiting network connectivity.</summary>
    PendingSync,

    /// <summary>Successfully uploaded to Supabase. IR number assigned via RPC.</summary>
    Submitted,

    /// <summary>Word + PDF documents generated and uploaded by Admin.</summary>
    Generated,

    /// <summary>Reviewed and approved by Manager (Phase 2).</summary>
    Approved,

    /// <summary>Rejected by Manager. Engineer must revise (Phase 2).</summary>
    Rejected
}
