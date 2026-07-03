using WorkFlowApp.Core.Models.Enums;
using WorkFlowApp.Core.Services.Interfaces;

namespace WorkFlowApp.Core.Services.LocalDatabase;

/// <summary>
/// Drains the local SQLite offline queue to Supabase once connectivity is available.
/// Each pending request is submitted via <see cref="IInspectionService.SubmitRequestAsync"/>,
/// which assigns the real IR number atomically; queued photos are then uploaded and
/// linked to the newly-synced request. Local rows are removed once synced.
/// </summary>
public class SyncService : ISyncService
{
    private readonly LocalDbService _localDb;
    private readonly IInspectionService _inspectionService;

    private bool _isDraining;

    public SyncService(LocalDbService localDb, IInspectionService inspectionService)
    {
        _localDb = localDb;
        _inspectionService = inspectionService;
    }

    public event EventHandler<int>? PendingCountChanged;

    public async Task<int> GetPendingCountAsync()
        => (await _localDb.GetPendingRequestsAsync()).Count;

    public async Task DrainQueueAsync()
    {
        // Avoid re-entrant drains (e.g. connectivity flapping while a drain is in progress).
        if (_isDraining) return;
        _isDraining = true;

        try
        {
            var pending = await _localDb.GetPendingRequestsAsync();

            foreach (var localRequest in pending)
            {
                try
                {
                    var localPhotos = await _localDb.GetPhotosForRequestAsync(localRequest.Id);

                    // SubmitRequestAsync inserts with the request's existing Id, so it
                    // is preserved across the local-to-remote transition.
                    localRequest.Status = IrStatus.PendingSync;
                    var synced = await _inspectionService.SubmitRequestAsync(localRequest);

                    if (localPhotos.Count > 0)
                    {
                        var localPaths = localPhotos
                            .Where(p => !string.IsNullOrEmpty(p.LocalUri))
                            .Select(p => p.LocalUri!);

                        await _inspectionService.UploadPhotosAsync(synced.Id, localPaths, synced.SubmittedBy);

                        foreach (var photo in localPhotos)
                            await _localDb.DeletePhotoAsync(photo);
                    }

                    await _localDb.DeleteRequestAsync(localRequest);
                }
                catch (Exception)
                {
                    // Leave this record queued — it will retry on the next drain
                    // (e.g. transient network failure mid-sync). Continue with the rest.
                }
            }
        }
        finally
        {
            _isDraining = false;
            PendingCountChanged?.Invoke(this, await GetPendingCountAsync());
        }
    }
}
