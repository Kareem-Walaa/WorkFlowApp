namespace WorkFlowApp.Core.Models;

/// <summary>
/// DOCX template registry. Each template corresponds to a .docx file
/// in Supabase Storage with {{PLACEHOLDER}} tokens.
/// Maps to the <c>document_templates</c> PostgreSQL table.
/// </summary>
[SQLite.Table("document_templates")]
[Postgrest.Attributes.Table("document_templates")]
public class DocumentTemplate : Postgrest.Models.BaseModel
{
    [SQLite.PrimaryKey, SQLite.AutoIncrement]
    [Postgrest.Attributes.PrimaryKey("id", false)]
    public int Id { get; set; }

    [SQLite.NotNull]
    [Postgrest.Attributes.Column("name")]
    public string Name { get; set; } = string.Empty;

    [Postgrest.Attributes.Column("name_ar")]
    public string? NameAr { get; set; }

    [Postgrest.Attributes.Column("description")]
    public string? Description { get; set; }

    /// <summary>
    /// Associated IR type. NULL means the template is available for all IR types.
    /// </summary>
    [Postgrest.Attributes.Column("ir_type_id")]
    public Guid? IrTypeId { get; set; }

    [SQLite.Ignore]
    public string? IrTypeName { get; set; }

    /// <summary>Path to the .docx file in Supabase Storage <c>document-templates</c> bucket.</summary>
    [SQLite.NotNull]
    [Postgrest.Attributes.Column("storage_path")]
    public string StoragePath { get; set; } = string.Empty;

    /// <summary>True for test/mock templates used during development.</summary>
    [Postgrest.Attributes.Column("is_mock")]
    public bool IsMock { get; set; } = false;

    [Postgrest.Attributes.Column("is_active")]
    public bool IsActive { get; set; } = true;

    [Postgrest.Attributes.Column("created_by")]
    public Guid? CreatedBy { get; set; }

    [Postgrest.Attributes.Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // ─── Display helpers ──────────────────────────────────────────────────
    [SQLite.Ignore]
    public string DisplayName => IsMock ? $"{Name} [Mock]" : Name;
}
