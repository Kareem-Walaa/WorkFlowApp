namespace WorkFlowApp.Core.Constants;

/// <summary>
/// Application-wide constants. Supabase credentials are loaded from
/// appsettings.json (excluded from git) — these are fallback placeholders only.
/// </summary>
public static class AppConstants
{
    // ─── Supabase ────────────────────────────────────────────────────────────
    public const string SupabaseUrlKey       = "Supabase:Url";
    public const string SupabaseAnonKeyKey   = "Supabase:AnonKey";

    // ─── Storage Buckets ─────────────────────────────────────────────────────
    public const string BucketDocuments      = "inspection-documents";
    public const string BucketPhotos         = "inspection-photos";
    public const string BucketTemplates      = "document-templates";

    // ─── Storage Path Patterns ───────────────────────────────────────────────
    public const string StorageDocxPath      = "docx/{0}/{0}.docx";   // {ir_number}
    public const string StoragePdfPath       = "pdf/{0}/{0}.pdf";     // {ir_number}
    public const string StoragePhotoPath     = "photos/{0}/{1}.jpg";  // {request_id}/{photo_id}

    // ─── Local Output Directories ────────────────────────────────────────────
    public const string LocalWordOutputDir   = "Word_Output";
    public const string LocalPdfOutputDir    = "PDF_Output";

    // ─── Local Offline Database (Android) ─────────────────────────────────────
    public const string LocalDbFileName      = "workflowapp_offline.db3";

    // ─── Supabase RPC ────────────────────────────────────────────────────────
    public const string RpcGetNextIrNumber   = "get_next_ir_number";

    // ─── Preferences Keys ────────────────────────────────────────────────────
    public const string PrefLanguage         = "app_language";
    public const string PrefNotifications    = "notifications_enabled";

    // ─── Supported Languages ─────────────────────────────────────────────────
    public const string LangEnglish          = "en";
    public const string LangArabic           = "ar";

    // ─── User Approval ───────────────────────────────────────────────────────
    /// <summary>Hard ceiling on the number of SuperAdmin accounts system-wide.</summary>
    public const int MaxSuperAdmins          = 2;
}
