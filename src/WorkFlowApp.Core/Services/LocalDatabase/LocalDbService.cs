using SQLite;
using WorkFlowApp.Core.Models;
using WorkFlowApp.Core.Models.Enums;

namespace WorkFlowApp.Core.Services.LocalDatabase;

/// <summary>
/// Local SQLite queue for offline-first form entry (Android). Stores
/// <see cref="InspectionRequest"/> rows with status Draft/PendingSync and their
/// attached photo local URIs until connectivity allows syncing to Supabase.
/// </summary>
public class LocalDbService
{
    private readonly SQLiteAsyncConnection _db;

    public LocalDbService(string databasePath)
    {
        _db = new SQLiteAsyncConnection(databasePath);
    }

    public async Task InitializeAsync()
    {
        await _db.CreateTableAsync<InspectionRequest>();
        await _db.CreateTableAsync<InspectionPhoto>();
    }

    // ─── Inspection Requests ────────────────────────────────────────────────

    public Task<int> SaveRequestAsync(InspectionRequest request)
        => _db.InsertOrReplaceAsync(request);

    public Task<List<InspectionRequest>> GetPendingRequestsAsync()
        => _db.Table<InspectionRequest>()
            .Where(r => r.Status == IrStatus.Draft || r.Status == IrStatus.PendingSync)
            .ToListAsync();

    public Task<int> DeleteRequestAsync(InspectionRequest request)
        => _db.DeleteAsync(request);

    // ─── Photos ──────────────────────────────────────────────────────────────

    public Task<int> SavePhotoAsync(InspectionPhoto photo)
        => _db.InsertOrReplaceAsync(photo);

    public Task<List<InspectionPhoto>> GetPhotosForRequestAsync(Guid requestId)
        => _db.Table<InspectionPhoto>()
            .Where(p => p.InspectionRequestId == requestId)
            .ToListAsync();

    public Task<int> DeletePhotoAsync(InspectionPhoto photo)
        => _db.DeleteAsync(photo);
}
