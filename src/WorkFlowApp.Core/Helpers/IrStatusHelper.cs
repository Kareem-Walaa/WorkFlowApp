using WorkFlowApp.Core.Models.Enums;

namespace WorkFlowApp.Core.Helpers;

/// <summary>
/// Maps IrStatus to display labels and hex color strings for badge rendering.
/// Colors match the design system defined in Colors.xaml.
/// </summary>
public static class IrStatusHelper
{
    public static string GetLabel(IrStatus status) => status switch
    {
        IrStatus.Draft       => "Draft",
        IrStatus.PendingSync => "Pending Sync",
        IrStatus.Submitted   => "Submitted",
        IrStatus.Generated   => "Generated",
        IrStatus.Approved    => "Approved",
        IrStatus.Rejected    => "Rejected",
        _                    => status.ToString()
    };

    public static string GetArabicLabel(IrStatus status) => status switch
    {
        IrStatus.Draft       => "مسودة",
        IrStatus.PendingSync => "في انتظار المزامنة",
        IrStatus.Submitted   => "مُقدَّم",
        IrStatus.Generated   => "تم الإنشاء",
        IrStatus.Approved    => "موافق عليه",
        IrStatus.Rejected    => "مرفوض",
        _                    => status.ToString()
    };

    /// <summary>Returns the hex background color for the status badge.</summary>
    public static string GetBadgeColor(IrStatus status) => status switch
    {
        IrStatus.Draft       => "#6B7280",   // Gray-500
        IrStatus.PendingSync => "#F59E0B",   // Amber-500
        IrStatus.Submitted   => "#3B82F6",   // Blue-500
        IrStatus.Generated   => "#22C55E",   // Green-500
        IrStatus.Approved    => "#14B8A6",   // Teal-500
        IrStatus.Rejected    => "#EF4444",   // Red-500
        _                    => "#6B7280"
    };

    /// <summary>Returns the DB string representation matching the PostgreSQL CHECK constraint.</summary>
    public static string ToDbString(IrStatus status) => status switch
    {
        IrStatus.Draft       => "draft",
        IrStatus.PendingSync => "pending_sync",
        IrStatus.Submitted   => "submitted",
        IrStatus.Generated   => "generated",
        IrStatus.Approved    => "approved",
        IrStatus.Rejected    => "rejected",
        _                    => status.ToString().ToLower()
    };

    /// <summary>Parses the DB string back to the enum.</summary>
    public static IrStatus FromDbString(string dbValue) => dbValue switch
    {
        "draft"        => IrStatus.Draft,
        "pending_sync" => IrStatus.PendingSync,
        "submitted"    => IrStatus.Submitted,
        "generated"    => IrStatus.Generated,
        "approved"     => IrStatus.Approved,
        "rejected"     => IrStatus.Rejected,
        _              => IrStatus.Draft
    };
}
