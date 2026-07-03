using WorkFlowApp.Core.Models;
using WorkFlowApp.Core.Models.Enums;

namespace WorkFlowApp.Core.Services.Interfaces;

/// <summary>Filter parameters for inspection request queries.</summary>
public record InspectionFilter(
    string? SearchText = null,
    IrStatus? Status = null,
    Guid? ProjectId = null,
    Guid? IrTypeId = null,
    string? Village = null,
    DateOnly? DateFrom = null,
    DateOnly? DateTo = null,
    Guid? SubmittedBy = null
);

/// <summary>
/// Inspection request CRUD, submission, and real-time subscriptions.
/// Implemented by MockInspectionService (Phase 4) and SupabaseInspectionService (Phase 6).
/// </summary>
public interface IInspectionService
{
    Task<IReadOnlyList<InspectionRequest>> GetRequestsAsync(InspectionFilter? filter = null);
    Task<InspectionRequest?> GetRequestByIdAsync(Guid id);
    Task<InspectionRequest> SubmitRequestAsync(InspectionRequest request);
    Task<InspectionRequest> UpdateRequestStatusAsync(Guid id, IrStatus newStatus);
    Task<IReadOnlyList<InspectionPhoto>> GetPhotosAsync(Guid requestId);

    /// <summary>Uploads local photo files to Storage and inserts their <c>inspection_photos</c> rows.</summary>
    Task<IReadOnlyList<InspectionPhoto>> UploadPhotosAsync(Guid requestId, IEnumerable<string> localFilePaths, Guid uploadedBy);

    /// <summary>Subscribe to real-time status changes. Call Dispose() to unsubscribe.</summary>
    Task<IDisposable> SubscribeToChangesAsync(Action<InspectionRequest> onChanged);
}
