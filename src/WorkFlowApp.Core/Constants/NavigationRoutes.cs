namespace WorkFlowApp.Core.Constants;

/// <summary>
/// Shell route constants used for navigation throughout the app.
/// All routes are registered in AppShell.xaml.
/// </summary>
public static class NavigationRoutes
{
    public const string Login              = "//Login";
    public const string SignUp             = "SignUp";
    public const string Shell              = "//Shell";

    // ─── Main Tabs ───────────────────────────────────────────────────────────
    public const string InspectionList     = "//Shell/Inspections";
    public const string NewInspection      = "//Shell/NewInspection";
    public const string Dashboard          = "//Shell/Dashboard";
    public const string Settings           = "//Shell/Settings";

    // ─── Push Navigation ─────────────────────────────────────────────────────
    public const string InspectionDetail   = "InspectionDetail";
    public const string TemplatePicker     = "TemplatePicker";
    public const string DocumentGeneration = "DocumentGeneration";

    // ─── Admin Tab ───────────────────────────────────────────────────────────
    public const string UserManagement     = "//Shell/Admin/Users";
    public const string ProjectManagement  = "//Shell/Admin/Projects";
    public const string IrTypeManagement   = "//Shell/Admin/IrTypes";

    // ─── Deep Link Pattern (used by push notifications) ───────────────────
    /// <summary>Usage: string.Format(InspectionDeepLink, requestId)</summary>
    public const string InspectionDeepLink = "//Shell/Inspections/InspectionDetail?id={0}";
}
