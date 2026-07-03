using Newtonsoft.Json;
using WorkFlowApp.Core.Models.Enums;
using WorkFlowApp.Core.Services.Supabase;

namespace WorkFlowApp.Core.Models;

/// <summary>
/// Core domain model — one row per Inspection Request.
/// Maps to the <c>inspection_requests</c> PostgreSQL table.
/// Also used as the SQLite local offline record.
/// </summary>
[SQLite.Table("inspection_requests")]
[Postgrest.Attributes.Table("inspection_requests")]
public class InspectionRequest : Postgrest.Models.BaseModel
{
    [SQLite.PrimaryKey]
    [Postgrest.Attributes.PrimaryKey("id", false)]
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Assigned by Supabase RPC <c>get_next_ir_number()</c> on sync.
    /// NULL while status is Draft or PendingSync.
    /// </summary>
    [Postgrest.Attributes.Column("ir_number")]
    public string? IrNumber { get; set; }

    [SQLite.NotNull]
    [Postgrest.Attributes.Column("project_id")]
    public Guid ProjectId { get; set; }

    [SQLite.NotNull]
    [Postgrest.Attributes.Column("ir_type_id")]
    public Guid IrTypeId { get; set; }

    // ─── Navigation helpers (not persisted — client-side join enrichment) ───
    [SQLite.Ignore] public string? ProjectName { get; set; }
    [SQLite.Ignore] public string? IrTypeName { get; set; }
    [SQLite.Ignore] public string? IrTypePrefix { get; set; }

    [SQLite.NotNull]
    [Postgrest.Attributes.Column("village")]
    public string Village { get; set; } = string.Empty;

    [SQLite.NotNull]
    [Postgrest.Attributes.Column("location")]
    public string Location { get; set; } = string.Empty;

    [Postgrest.Attributes.Column("chainage")]
    public string? Chainage { get; set; }

    [Postgrest.Attributes.Column("route_name")]
    public string? RouteName { get; set; }

    [Postgrest.Attributes.Column("drawing_number")]
    public string? DrawingNumber { get; set; }

    [Postgrest.Attributes.Column("cable_size")]
    public string? CableSize { get; set; }

    [Postgrest.Attributes.Column("drum_number")]
    public string? DrumNumber { get; set; }

    [Postgrest.Attributes.Column("quantity")]
    public decimal? Quantity { get; set; }

    [Postgrest.Attributes.Column("quantity_unit")]
    public string? QuantityUnit { get; set; }

    [SQLite.NotNull]
    [Postgrest.Attributes.Column("inspection_date")]
    [JsonConverter(typeof(DateOnlyJsonConverter))]
    public DateOnly InspectionDate { get; set; }

    [SQLite.NotNull]
    [Postgrest.Attributes.Column("submitted_by")]
    public Guid SubmittedBy { get; set; }

    [SQLite.Ignore] public string? SubmittedByName { get; set; }

    [SQLite.NotNull]
    [Postgrest.Attributes.Column("status")]
    [JsonConverter(typeof(SnakeCaseEnumConverter<IrStatus>))]
    public IrStatus Status { get; set; } = IrStatus.Draft;

    [Postgrest.Attributes.Column("gps_latitude")]
    public double? GpsLatitude { get; set; }

    [Postgrest.Attributes.Column("gps_longitude")]
    public double? GpsLongitude { get; set; }

    /// <summary>True once successfully synced to Supabase.</summary>
    [Postgrest.Attributes.Column("is_synced")]
    public bool IsSynced { get; set; } = false;

    [Postgrest.Attributes.Column("notes")]
    public string? Notes { get; set; }

    [Postgrest.Attributes.Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Postgrest.Attributes.Column("updated_at")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Soft-delete timestamp. NULL = active.</summary>
    [Postgrest.Attributes.Column("deleted_at")]
    public DateTime? DeletedAt { get; set; }

    // ─── Computed helpers ─────────────────────────────────────────────────
    [SQLite.Ignore]
    public string DisplayNumber => IrNumber ?? $"[{Status}]";

    [SQLite.Ignore]
    public bool IsEditable => Status is IrStatus.Draft or IrStatus.PendingSync;

    [SQLite.Ignore]
    public bool CanGenerateDocument => Status == IrStatus.Submitted;
}
