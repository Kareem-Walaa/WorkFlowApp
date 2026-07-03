using WorkFlowApp.Core.Models;
using WorkFlowApp.Core.Models.Enums;
using WorkFlowApp.Core.Services.Interfaces;

namespace WorkFlowApp.Core.Services.Mock;

public class MockInspectionService : IInspectionService
{
    private static readonly Guid _adminId     = Guid.Parse("00000000-0000-0000-0000-000000000001");
    private static readonly Guid _inspectorId = Guid.Parse("00000000-0000-0000-0000-000000000002");

    private static readonly Guid _proj1 = Guid.Parse("10000000-0000-0000-0000-000000000001");
    private static readonly Guid _proj2 = Guid.Parse("10000000-0000-0000-0000-000000000002");
    private static readonly Guid _proj3 = Guid.Parse("10000000-0000-0000-0000-000000000003");

    private static readonly Guid _typeCAB = Guid.Parse("20000000-0000-0000-0000-000000000001");
    private static readonly Guid _typeTR  = Guid.Parse("20000000-0000-0000-0000-000000000002");
    private static readonly Guid _typeJNT = Guid.Parse("20000000-0000-0000-0000-000000000003");
    private static readonly Guid _typeCIV = Guid.Parse("20000000-0000-0000-0000-000000000004");

    private readonly List<InspectionRequest> _requests;

    public MockInspectionService()
    {
        _requests = BuildSeed();
    }

    public Task<IReadOnlyList<InspectionRequest>> GetRequestsAsync(InspectionFilter? filter = null)
    {
        IEnumerable<InspectionRequest> result = _requests.Where(r => r.DeletedAt is null);

        if (filter is not null)
        {
            if (filter.Status.HasValue)
                result = result.Where(r => r.Status == filter.Status.Value);

            if (filter.ProjectId.HasValue)
                result = result.Where(r => r.ProjectId == filter.ProjectId.Value);

            if (filter.IrTypeId.HasValue)
                result = result.Where(r => r.IrTypeId == filter.IrTypeId.Value);

            if (!string.IsNullOrWhiteSpace(filter.Village))
                result = result.Where(r => r.Village.Contains(filter.Village, StringComparison.OrdinalIgnoreCase));

            if (!string.IsNullOrWhiteSpace(filter.SearchText))
            {
                var q = filter.SearchText.ToLowerInvariant();
                result = result.Where(r =>
                    (r.IrNumber?.ToLowerInvariant().Contains(q) ?? false) ||
                    r.Village.ToLowerInvariant().Contains(q) ||
                    r.Location.ToLowerInvariant().Contains(q) ||
                    (r.ProjectName?.ToLowerInvariant().Contains(q) ?? false));
            }

            if (filter.DateFrom.HasValue)
                result = result.Where(r => r.InspectionDate >= filter.DateFrom.Value);

            if (filter.DateTo.HasValue)
                result = result.Where(r => r.InspectionDate <= filter.DateTo.Value);
        }

        return Task.FromResult<IReadOnlyList<InspectionRequest>>(
            result.OrderByDescending(r => r.CreatedAt).ToList());
    }

    public Task<InspectionRequest?> GetRequestByIdAsync(Guid id)
        => Task.FromResult(_requests.FirstOrDefault(r => r.Id == id));

    public Task<InspectionRequest> SubmitRequestAsync(InspectionRequest request)
    {
        request.Status    = IrStatus.Submitted;
        request.IrNumber  = $"IR-MOCK-{_requests.Count + 1:000}";
        request.IsSynced  = false;
        request.CreatedAt = DateTime.UtcNow;
        request.UpdatedAt = DateTime.UtcNow;

        EnrichNavigation(request);
        _requests.Add(request);
        return Task.FromResult(request);
    }

    public Task<InspectionRequest> UpdateRequestStatusAsync(Guid id, IrStatus newStatus)
    {
        var req = _requests.FirstOrDefault(r => r.Id == id)
                  ?? throw new InvalidOperationException($"Request {id} not found.");
        req.Status    = newStatus;
        req.UpdatedAt = DateTime.UtcNow;
        return Task.FromResult(req);
    }

    public Task<IReadOnlyList<InspectionPhoto>> GetPhotosAsync(Guid requestId)
        => Task.FromResult<IReadOnlyList<InspectionPhoto>>(Array.Empty<InspectionPhoto>());

    public Task<IReadOnlyList<InspectionPhoto>> UploadPhotosAsync(Guid requestId, IEnumerable<string> localFilePaths, Guid uploadedBy)
        => Task.FromResult<IReadOnlyList<InspectionPhoto>>(
            localFilePaths.Select(p => new InspectionPhoto
            {
                InspectionRequestId = requestId,
                UploadedBy = uploadedBy,
                LocalUri = p,
                IsSynced = true,
            }).ToList());

    public Task<IDisposable> SubscribeToChangesAsync(Action<InspectionRequest> onChanged)
        => Task.FromResult<IDisposable>(NoOpDisposable.Instance);

    // ─── Seed Data ────────────────────────────────────────────────────────

    private List<InspectionRequest> BuildSeed()
    {
        var now = DateTime.UtcNow;
        var items = new List<InspectionRequest>
        {
            Make("IR-2024-001", _proj1, "Northern Grid", _typeCAB, "Laying", "Al-Rawdah",     "KM 12+500", IrStatus.Approved,    _adminId,     -60),
            Make("IR-2024-002", _proj1, "Northern Grid", _typeTR,  "Laying", "Al-Khobar",     "Substation B", IrStatus.Generated, _inspectorId, -55),
            Make("IR-2024-003", _proj2, "Eastern Ring",  _typeJNT, "Laying", "Dammam East",   "MH-14",      IrStatus.Submitted,  _inspectorId, -40),
            Make("IR-2024-004", _proj2, "Eastern Ring",  _typeCIV, "Laying", "Qatif",         "Road 7",     IrStatus.Submitted,  _adminId,     -35),
            Make("IR-2024-005", _proj3, "Southern Link", _typeCAB, "Laying", "Al-Ahsa",       "Block 4",    IrStatus.Submitted,  _inspectorId, -28),
            Make("IR-2024-006", _proj1, "Northern Grid", _typeTR,  "Laying", "Al-Rawdah",     "Substation C", IrStatus.Generated, _adminId,   -22),
            Make("IR-2024-007", _proj3, "Southern Link", _typeJNT, "Laying", "Al-Hofuf",      "MH-22",      IrStatus.Approved,   _inspectorId, -20),
            Make("IR-2024-008", _proj2, "Eastern Ring",  _typeCAB, "Laying", "Jubail",        "Zone 5",     IrStatus.Rejected,   _adminId,     -18),
            Make(null,          _proj1, "Northern Grid", _typeCIV, "Laying", "Ras Tanura",    "Pier 3",     IrStatus.PendingSync,_inspectorId, -10),
            Make(null,          _proj2, "Eastern Ring",  _typeCAB, "Laying", "Tarut",         "Road 12",    IrStatus.Draft,      _inspectorId, -8),
            Make(null,          _proj3, "Southern Link", _typeTR,  "Laying", "Al-Mubarraz",   "SS Block 9", IrStatus.Draft,      _adminId,     -5),
            Make("IR-2024-009", _proj3, "Southern Link", _typeJNT, "Laying", "Udhailiyah",    "MH-03",      IrStatus.Submitted,  _inspectorId, -3),
            Make("IR-2024-010", _proj1, "Northern Grid", _typeCAB, "Laying", "Abu Ali Island","Section 2",  IrStatus.Generated,  _adminId,     -2),
            Make("IR-2024-011", _proj2, "Eastern Ring",  _typeCIV, "Laying", "Al-Aziziyah",  "Road 18",    IrStatus.Approved,   _inspectorId, -1),
            Make(null,          _proj1, "Northern Grid", _typeJNT, "Laying", "Al-Khobar",     "MH-07",      IrStatus.Draft,      _inspectorId,  0),
            Make(null,          _proj3, "Southern Link", _typeCAB, "Laying", "Dammam East",   "KM 3+200",   IrStatus.PendingSync,_adminId,      0),
            Make("IR-2024-012", _proj2, "Eastern Ring",  _typeTR,  "Laying", "Qatif",         "Trans Bay 2",IrStatus.Submitted,  _inspectorId, -1),
            Make("IR-2024-013", _proj1, "Northern Grid", _typeCAB, "Laying", "Al-Rawdah",     "KM 8+100",   IrStatus.Rejected,   _adminId,     -4),
            Make("IR-2024-014", _proj3, "Southern Link", _typeCIV, "Laying", "Al-Ahsa",       "Road 22",    IrStatus.Generated,  _inspectorId, -6),
            Make("IR-2024-015", _proj2, "Eastern Ring",  _typeJNT, "Laying", "Jubail",        "MH-31",      IrStatus.Approved,   _adminId,     -9),
        };
        return items;
    }

    private InspectionRequest Make(
        string? irNumber,
        Guid projectId, string projectName,
        Guid irTypeId,
        string irTypeName,
        string village,
        string location,
        IrStatus status,
        Guid submittedBy,
        int daysOffset)
    {
        return new InspectionRequest
        {
            Id             = Guid.NewGuid(),
            IrNumber       = irNumber,
            ProjectId      = projectId,
            ProjectName    = projectName,
            IrTypeId       = irTypeId,
            IrTypeName     = irTypeName,
            Village        = village,
            Location       = location,
            InspectionDate = DateOnly.FromDateTime(DateTime.Today.AddDays(daysOffset)),
            Status         = status,
            SubmittedBy    = submittedBy,
            SubmittedByName = submittedBy == _adminId ? "Admin User" : "Ahmed Al-Rashid",
            IsSynced       = status != IrStatus.Draft && status != IrStatus.PendingSync,
            CreatedAt      = DateTime.UtcNow.AddDays(daysOffset),
            UpdatedAt      = DateTime.UtcNow.AddDays(daysOffset / 2),
        };
    }

    private void EnrichNavigation(InspectionRequest r)
    {
        r.ProjectName = r.ProjectId == _proj1 ? "Northern Grid"
                      : r.ProjectId == _proj2 ? "Eastern Ring"
                      : "Southern Link";
        r.IrTypeName  = r.IrTypeId  == _typeCAB ? "Cable Laying"
                      : r.IrTypeId  == _typeTR  ? "Transformer"
                      : r.IrTypeId  == _typeJNT ? "Joint"
                      : "Civil Works";
    }

    private sealed class NoOpDisposable : IDisposable
    {
        public static readonly NoOpDisposable Instance = new();
        public void Dispose() { }
    }
}
