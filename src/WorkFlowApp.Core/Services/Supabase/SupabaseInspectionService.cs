using SupabaseClient = global::Supabase.Client;
using WorkFlowApp.Core.Constants;
using WorkFlowApp.Core.Models;
using WorkFlowApp.Core.Models.Enums;
using WorkFlowApp.Core.Services.Interfaces;

namespace WorkFlowApp.Core.Services.Supabase;

public class SupabaseInspectionService : IInspectionService
{
    private readonly SupabaseClient _client;
    private readonly IProjectService _projectService;
    private readonly IIrTypeService _irTypeService;
    private readonly IStorageService _storageService;

    public SupabaseInspectionService(SupabaseClient client, IProjectService projectService, IIrTypeService irTypeService, IStorageService storageService)
    {
        _client = client;
        _projectService = projectService;
        _irTypeService = irTypeService;
        _storageService = storageService;
    }

    public async Task<IReadOnlyList<InspectionRequest>> GetRequestsAsync(InspectionFilter? filter = null)
    {
        var query = _client.From<InspectionRequest>().Filter(r => r.DeletedAt, Postgrest.Constants.Operator.Is, null as string);

        if (filter is not null)
        {
            if (filter.Status.HasValue)
                query = query.Filter(r => r.Status, Postgrest.Constants.Operator.Equals, filter.Status.Value);

            if (filter.ProjectId.HasValue)
                query = query.Filter(r => r.ProjectId, Postgrest.Constants.Operator.Equals, filter.ProjectId.Value);

            if (filter.IrTypeId.HasValue)
                query = query.Filter(r => r.IrTypeId, Postgrest.Constants.Operator.Equals, filter.IrTypeId.Value);

            if (!string.IsNullOrWhiteSpace(filter.Village))
                query = query.Filter(r => r.Village, Postgrest.Constants.Operator.ILike, $"%{filter.Village}%");

            if (filter.DateFrom.HasValue)
                query = query.Filter(r => r.InspectionDate, Postgrest.Constants.Operator.GreaterThanOrEqual, filter.DateFrom.Value.ToString("yyyy-MM-dd"));

            if (filter.DateTo.HasValue)
                query = query.Filter(r => r.InspectionDate, Postgrest.Constants.Operator.LessThanOrEqual, filter.DateTo.Value.ToString("yyyy-MM-dd"));

            if (filter.SubmittedBy.HasValue)
                query = query.Filter(r => r.SubmittedBy, Postgrest.Constants.Operator.Equals, filter.SubmittedBy.Value);
        }

        var response = await query.Order(r => r.CreatedAt, Postgrest.Constants.Ordering.Descending).Get();
        var requests = response.Models;

        await EnrichNavigationAsync(requests);

        // Client-side free-text search (spans multiple columns; simplest correct
        // approach without a Postgres full-text search column).
        if (!string.IsNullOrWhiteSpace(filter?.SearchText))
        {
            var q = filter.SearchText.ToLowerInvariant();
            requests = requests.Where(r =>
                (r.IrNumber?.ToLowerInvariant().Contains(q) ?? false) ||
                r.Village.ToLowerInvariant().Contains(q) ||
                r.Location.ToLowerInvariant().Contains(q) ||
                (r.ProjectName?.ToLowerInvariant().Contains(q) ?? false)).ToList();
        }

        return requests;
    }

    public async Task<InspectionRequest?> GetRequestByIdAsync(Guid id)
    {
        var request = await _client.From<InspectionRequest>()
            .Where(r => r.Id == id)
            .Single();

        if (request is not null)
            await EnrichNavigationAsync([request]);

        return request;
    }

    public async Task<InspectionRequest> SubmitRequestAsync(InspectionRequest request)
    {
        request.Status = IrStatus.Submitted;
        request.IsSynced = true;
        request.UpdatedAt = DateTime.UtcNow;

        // IR number is assigned atomically server-side — never generated locally.
        var rpcResponse = await _client.Rpc(AppConstants.RpcGetNextIrNumber,
            new Dictionary<string, object> { ["p_ir_type_id"] = request.IrTypeId });
        request.IrNumber = rpcResponse.Content?.Trim('"');

        var response = await _client.From<InspectionRequest>().Insert(request);
        var saved = response.Models.Single();
        await EnrichNavigationAsync([saved]);
        return saved;
    }

    public async Task<InspectionRequest> UpdateRequestStatusAsync(Guid id, IrStatus newStatus)
    {
        var response = await _client.From<InspectionRequest>()
            .Where(r => r.Id == id)
            .Set(r => r.Status!, newStatus)
            .Update();

        var updated = response.Models.Single();
        await EnrichNavigationAsync([updated]);
        return updated;
    }

    public async Task<IReadOnlyList<InspectionPhoto>> GetPhotosAsync(Guid requestId)
    {
        var response = await _client.From<InspectionPhoto>()
            .Where(p => p.InspectionRequestId == requestId)
            .Get();
        return response.Models;
    }

    public async Task<IReadOnlyList<InspectionPhoto>> UploadPhotosAsync(Guid requestId, IEnumerable<string> localFilePaths, Guid uploadedBy)
    {
        var uploaded = new List<InspectionPhoto>();

        foreach (var localPath in localFilePaths)
        {
            var photo = new InspectionPhoto
            {
                InspectionRequestId = requestId,
                UploadedBy = uploadedBy,
            };

            var storagePath = string.Format(AppConstants.StoragePhotoPath, requestId, photo.Id);
            var url = await _storageService.UploadFileAsync(AppConstants.BucketPhotos, storagePath, localPath, "image/jpeg");

            photo.StoragePath = storagePath;
            photo.PhotoUrl = url;
            photo.IsSynced = true;

            var response = await _client.From<InspectionPhoto>().Insert(photo);
            uploaded.Add(response.Models.Single());
        }

        return uploaded;
    }

    public async Task<IDisposable> SubscribeToChangesAsync(Action<InspectionRequest> onChanged)
    {
        var channel = _client.Realtime.Channel("realtime", "public", "inspection_requests");

        void Handler(global::Supabase.Realtime.Interfaces.IRealtimeChannel _, global::Supabase.Realtime.PostgresChanges.PostgresChangesResponse change)
        {
            var updated = change.Model<InspectionRequest>();
            if (updated is not null)
                onChanged(updated);
        }

        channel.AddPostgresChangeHandler(global::Supabase.Realtime.PostgresChanges.PostgresChangesOptions.ListenType.All, Handler);
        await channel.Subscribe();

        return new RealtimeSubscription(channel, Handler);
    }

    private sealed class RealtimeSubscription : IDisposable
    {
        private readonly global::Supabase.Realtime.Interfaces.IRealtimeChannel _channel;
        private readonly global::Supabase.Realtime.Interfaces.IRealtimeChannel.PostgresChangesHandler _handler;

        public RealtimeSubscription(
            global::Supabase.Realtime.Interfaces.IRealtimeChannel channel,
            global::Supabase.Realtime.Interfaces.IRealtimeChannel.PostgresChangesHandler handler)
        {
            _channel = channel;
            _handler = handler;
        }

        public void Dispose() => _channel.RemovePostgresChangeHandler(
            global::Supabase.Realtime.PostgresChanges.PostgresChangesOptions.ListenType.All, _handler);
    }

    // ─── Navigation Enrichment (client-side joins) ─────────────────────────

    private async Task EnrichNavigationAsync(IReadOnlyList<InspectionRequest> requests)
    {
        if (requests.Count == 0) return;

        var projects = (await _projectService.GetAllProjectsAsync()).ToDictionary(p => p.Id);
        var irTypes = (await _irTypeService.GetAllIrTypesAsync()).ToDictionary(t => t.Id);

        foreach (var r in requests)
        {
            if (projects.TryGetValue(r.ProjectId, out var project))
                r.ProjectName = project.Name;

            if (irTypes.TryGetValue(r.IrTypeId, out var irType))
            {
                r.IrTypeName = irType.Name;
                r.IrTypePrefix = irType.Prefix;
            }
        }
    }

}
