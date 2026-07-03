namespace WorkFlowApp.Core.Models;

/// <summary>Village lookup. Ensures consistent naming across all IRs.</summary>
[SQLite.Table("villages")]
[Postgrest.Attributes.Table("villages")]
public class Village : Postgrest.Models.BaseModel
{
    [SQLite.PrimaryKey, SQLite.AutoIncrement]
    [Postgrest.Attributes.PrimaryKey("id", false)]
    public int Id { get; set; }

    [SQLite.NotNull]
    [Postgrest.Attributes.Column("name")]
    public string Name { get; set; } = string.Empty;

    [Postgrest.Attributes.Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
