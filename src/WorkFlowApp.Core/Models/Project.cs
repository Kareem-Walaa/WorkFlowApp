namespace WorkFlowApp.Core.Models;

/// <summary>
/// Construction/inspection project. Every IR must belong to a project.
/// Maps to the <c>projects</c> PostgreSQL table.
/// </summary>
[SQLite.Table("projects")]
[Postgrest.Attributes.Table("projects")]
public class Project : Postgrest.Models.BaseModel
{
    [SQLite.PrimaryKey]
    [Postgrest.Attributes.PrimaryKey("id", false)]
    public Guid Id { get; set; } = Guid.NewGuid();

    [SQLite.NotNull]
    [Postgrest.Attributes.Column("name")]
    public string Name { get; set; } = string.Empty;

    [Postgrest.Attributes.Column("client")]
    public string? Client { get; set; }

    [Postgrest.Attributes.Column("consultant")]
    public string? Consultant { get; set; }

    [Postgrest.Attributes.Column("contractor")]
    public string? Contractor { get; set; }

    [Postgrest.Attributes.Column("location")]
    public string? Location { get; set; }

    /// <summary>False = archived (hidden from IR form dropdown).</summary>
    [Postgrest.Attributes.Column("is_active")]
    public bool IsActive { get; set; } = true;

    [Postgrest.Attributes.Column("created_by")]
    public Guid? CreatedBy { get; set; }

    [Postgrest.Attributes.Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // ─── Display helper ───────────────────────────────────────────────────
    [SQLite.Ignore]
    public string DisplayName => IsActive ? Name : $"{Name} (Archived)";
}
