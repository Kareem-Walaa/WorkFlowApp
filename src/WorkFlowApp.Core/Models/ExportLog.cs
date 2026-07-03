namespace WorkFlowApp.Core.Models;

/// <summary>
/// Audit record of an Excel/CSV export run from the desktop app.
/// Maps to the <c>export_log</c> PostgreSQL table.
/// </summary>
[Postgrest.Attributes.Table("export_log")]
public class ExportLog : Postgrest.Models.BaseModel
{
    [Postgrest.Attributes.PrimaryKey("id", false)]
    public long Id { get; set; }

    [Postgrest.Attributes.Column("exported_by")]
    public Guid ExportedBy { get; set; }

    [Postgrest.Attributes.Column("export_type")]
    public string ExportType { get; set; } = string.Empty;

    [Postgrest.Attributes.Column("row_count")]
    public int RowCount { get; set; }

    [Postgrest.Attributes.Column("file_format")]
    public string FileFormat { get; set; } = "xlsx";

    [Postgrest.Attributes.Column("exported_at")]
    public DateTime ExportedAt { get; set; } = DateTime.UtcNow;
}
