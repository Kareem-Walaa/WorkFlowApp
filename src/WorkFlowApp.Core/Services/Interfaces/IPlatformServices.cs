using WorkFlowApp.Core.Models;

namespace WorkFlowApp.Core.Services.Interfaces;

/// <summary>
/// Offline sync — drains the local SQLite queue to Supabase (Android).
/// </summary>
public interface ISyncService
{
    Task DrainQueueAsync();
    Task<int> GetPendingCountAsync();
    event EventHandler<int> PendingCountChanged;
}

/// <summary>
/// Document generation pipeline — DOCX creation + PDF conversion + Supabase upload.
/// Windows Desktop only — this interface is only registered in the DI container
/// when running on Windows.
/// </summary>
public interface IDocumentService
{
    /// <summary>
    /// Runs the full generation pipeline. Reports 0-based step indices via
    /// <paramref name="progress"/>: 0=Downloading template, 1=Generating DOCX,
    /// 2=Converting to PDF, 3=Uploading to storage.
    /// </summary>
    Task<GeneratedDocument> GenerateAsync(InspectionRequest request, DocumentTemplate template, IProgress<int>? progress = null);
}

/// <summary>
/// Export to Excel/CSV (Windows Desktop only).
/// </summary>
public interface IExportService
{
    Task ExportToExcelAsync(string exportType, object? filters, string outputPath);
    Task ExportToCsvAsync(string exportType, object? filters, string outputPath);
}

/// <summary>
/// Push notification device token management.
/// </summary>
public interface INotificationService
{
    Task RegisterDeviceTokenAsync(string token, string platform);
    Task UpdatePreferenceAsync(bool enabled);
}
