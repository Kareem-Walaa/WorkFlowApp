namespace WorkFlowApp.Core.Models;

/// <summary>
/// IR category with a unique prefix and atomic counter for IR number generation.
/// Maps to the <c>ir_types</c> PostgreSQL table.
/// Replaces the old flat work_types lookup.
/// </summary>
[SQLite.Table("ir_types")]
[Postgrest.Attributes.Table("ir_types")]
public class IrType : Postgrest.Models.BaseModel
{
    [SQLite.PrimaryKey]
    [Postgrest.Attributes.PrimaryKey("id", false)]
    public Guid Id { get; set; } = Guid.NewGuid();

    [SQLite.NotNull]
    [Postgrest.Attributes.Column("name")]
    public string Name { get; set; } = string.Empty;

    /// <summary>Arabic display name.</summary>
    [Postgrest.Attributes.Column("name_ar")]
    public string? NameAr { get; set; }

    /// <summary>
    /// Unique short prefix used in IR numbers (e.g. "CAB", "TR", "JNT", "CIV").
    /// NEVER editable after creation — changing would break existing IR numbers.
    /// </summary>
    [SQLite.NotNull]
    [Postgrest.Attributes.Column("prefix")]
    public string Prefix { get; set; } = string.Empty;

    /// <summary>
    /// Atomic counter. Read-only from the client — only the Supabase RPC
    /// <c>get_next_ir_number()</c> increments this value.
    /// </summary>
    [Postgrest.Attributes.Column("current_number")]
    public int CurrentNumber { get; set; } = 0;

    [Postgrest.Attributes.Column("is_active")]
    public bool IsActive { get; set; } = true;

    [Postgrest.Attributes.Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // ─── Display helpers ──────────────────────────────────────────────────
    [SQLite.Ignore]
    public string DisplayName => string.IsNullOrEmpty(NameAr) ? Name : $"{Name} ({NameAr})";

    [SQLite.Ignore]
    public string NextNumberPreview => $"{Prefix}-{(CurrentNumber + 1):D4}";
}
