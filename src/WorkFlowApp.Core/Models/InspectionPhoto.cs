namespace WorkFlowApp.Core.Models;

/// <summary>
/// Photo attachment for an Inspection Request.
/// On Android, photos are stored locally first (local_uri), then uploaded to Supabase Storage.
/// Maps to the <c>inspection_photos</c> PostgreSQL table.
/// </summary>
[SQLite.Table("inspection_photos")]
[Postgrest.Attributes.Table("inspection_photos")]
public class InspectionPhoto : Postgrest.Models.BaseModel
{
    [SQLite.PrimaryKey]
    [Postgrest.Attributes.PrimaryKey("id", false)]
    public Guid Id { get; set; } = Guid.NewGuid();

    [SQLite.NotNull]
    [Postgrest.Attributes.Column("inspection_request_id")]
    public Guid InspectionRequestId { get; set; }

    /// <summary>Supabase Storage public or signed URL. Set after upload.</summary>
    [Postgrest.Attributes.Column("photo_url")]
    public string? PhotoUrl { get; set; }

    /// <summary>Internal storage path for signed URL generation.</summary>
    [Postgrest.Attributes.Column("storage_path")]
    public string? StoragePath { get; set; }

    /// <summary>
    /// Temporary local file path on device.
    /// Cleared (set to null) after successful upload to Supabase Storage.
    /// </summary>
    [Postgrest.Attributes.Column("local_uri")]
    public string? LocalUri { get; set; }

    /// <summary>True once successfully uploaded to Supabase Storage.</summary>
    [Postgrest.Attributes.Column("is_synced")]
    public bool IsSynced { get; set; } = false;

    [SQLite.NotNull]
    [Postgrest.Attributes.Column("uploaded_by")]
    public Guid UploadedBy { get; set; }

    [Postgrest.Attributes.Column("uploaded_at")]
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

    // ─── Display helper ───────────────────────────────────────────────────
    /// <summary>
    /// Returns the best available image source — local URI if not yet synced,
    /// cloud URL once uploaded.
    /// </summary>
    [SQLite.Ignore]
    public string? DisplayUri => IsSynced ? PhotoUrl : LocalUri;
}
