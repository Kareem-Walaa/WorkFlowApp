namespace WorkFlowApp.Core.Models;

/// <summary>
/// Tracks every document generation event for an Inspection Request.
/// Maps to the <c>generated_documents</c> PostgreSQL table.
/// </summary>
[SQLite.Table("generated_documents")]
[Postgrest.Attributes.Table("generated_documents")]
public class GeneratedDocument : Postgrest.Models.BaseModel
{
    [SQLite.PrimaryKey, SQLite.AutoIncrement]
    [Postgrest.Attributes.PrimaryKey("id", false)]
    public long Id { get; set; }

    [SQLite.NotNull]
    [Postgrest.Attributes.Column("request_id")]
    public Guid RequestId { get; set; }

    [Postgrest.Attributes.Column("template_id")]
    public int? TemplateId { get; set; }

    [SQLite.NotNull]
    [Postgrest.Attributes.Column("generated_by")]
    public Guid GeneratedBy { get; set; }

    [SQLite.Ignore] public string? GeneratedByName { get; set; }

    // ─── Cloud Storage ────────────────────────────────────────────────────
    [Postgrest.Attributes.Column("docx_path")] public string? DocxPath { get; set; }
    [Postgrest.Attributes.Column("pdf_path")]  public string? PdfPath { get; set; }
    [Postgrest.Attributes.Column("docx_url")]  public string? DocxUrl { get; set; }
    [Postgrest.Attributes.Column("pdf_url")]   public string? PdfUrl { get; set; }

    // ─── Local paths (Windows desktop only, not persisted) ────────────────
    [SQLite.Ignore] public string? LocalDocxPath { get; set; }
    [SQLite.Ignore] public string? LocalPdfPath { get; set; }

    [Postgrest.Attributes.Column("generated_at")]
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
}
