#if WINDOWS
using MiniSoftware;
using SupabaseClient = global::Supabase.Client;
using WorkFlowApp.Core.Constants;
using WorkFlowApp.Core.Models;
using WorkFlowApp.Core.Services.Interfaces;

namespace WorkFlowApp.App.Services.Platform;

/// <summary>
/// Windows-only document generation pipeline: downloads the selected .docx template,
/// fills {{PLACEHOLDER}} tokens with MiniWord, converts to PDF via MS Word COM Interop,
/// uploads both files to Supabase Storage, and records the event in generated_documents.
/// </summary>
public class DocumentGenerationService : IDocumentService
{
    private readonly IStorageService _storageService;
    private readonly SupabaseClient _client;

    public DocumentGenerationService(IStorageService storageService, SupabaseClient client)
    {
        _storageService = storageService;
        _client = client;
    }

    public async Task<GeneratedDocument> GenerateAsync(InspectionRequest request, DocumentTemplate template, IProgress<int>? progress = null)
    {
        if (string.IsNullOrEmpty(request.IrNumber))
            throw new InvalidOperationException("Cannot generate a document for a request without an assigned IR number.");

        var irNumber = request.IrNumber;
        var wordDir = Path.Combine(FileSystem.AppDataDirectory, AppConstants.LocalWordOutputDir);
        var pdfDir  = Path.Combine(FileSystem.AppDataDirectory, AppConstants.LocalPdfOutputDir);
        Directory.CreateDirectory(wordDir);
        Directory.CreateDirectory(pdfDir);

        var localDocxPath = Path.Combine(wordDir, $"{irNumber}.docx");
        var localPdfPath  = Path.Combine(pdfDir, $"{irNumber}.pdf");

        // ─── 1. Download template ───────────────────────────────────────────
        progress?.Report(0);
        var templateBytes = await _storageService.DownloadAsync(AppConstants.BucketTemplates, template.StoragePath);

        // ─── 2. Fill placeholders, save DOCX ────────────────────────────────
        progress?.Report(1);
        var currentUser = await _client.From<UserProfile>().Where(p => p.Id == request.SubmittedBy).Single();
        var placeholders = BuildPlaceholders(request, currentUser?.FullName ?? "Unknown");
        MiniWord.SaveAsByTemplate(localDocxPath, templateBytes, placeholders);

        // ─── 3. Convert to PDF via Word COM Interop ─────────────────────────
        progress?.Report(2);
        ConvertDocxToPdf(localDocxPath, localPdfPath);

        // ─── 4. Upload DOCX + PDF ────────────────────────────────────────────
        progress?.Report(3);
        var docxStoragePath = string.Format(AppConstants.StorageDocxPath, irNumber);
        var pdfStoragePath  = string.Format(AppConstants.StoragePdfPath, irNumber);

        var docxUrl = await _storageService.UploadFileAsync(AppConstants.BucketDocuments, docxStoragePath, localDocxPath,
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document");
        var pdfUrl = await _storageService.UploadFileAsync(AppConstants.BucketDocuments, pdfStoragePath, localPdfPath, "application/pdf");

        // ─── 5. Record generation + advance status ──────────────────────────
        var generatedBy = _client.Auth.CurrentUser?.Id is string uid ? Guid.Parse(uid) : request.SubmittedBy;

        var doc = new GeneratedDocument
        {
            RequestId     = request.Id,
            TemplateId    = template.Id,
            GeneratedBy   = generatedBy,
            DocxPath      = docxStoragePath,
            PdfPath       = pdfStoragePath,
            DocxUrl       = docxUrl,
            PdfUrl        = pdfUrl,
            LocalDocxPath = localDocxPath,
            LocalPdfPath  = localPdfPath,
        };

        var inserted = await _client.From<GeneratedDocument>().Insert(doc);
        var saved = inserted.Models.Single();
        saved.LocalDocxPath = localDocxPath;
        saved.LocalPdfPath  = localPdfPath;

        await _client.From<InspectionRequest>()
            .Where(r => r.Id == request.Id)
            .Set(r => r.Status!, Core.Models.Enums.IrStatus.Generated)
            .Update();

        return saved;
    }

    private static Dictionary<string, object> BuildPlaceholders(InspectionRequest request, string submittedByName) => new()
    {
        ["DOC_NUMBER"]       = request.IrNumber ?? string.Empty,
        ["IR_NUMBER"]        = request.IrNumber ?? string.Empty,
        ["PROJECT"]          = request.ProjectName ?? string.Empty,
        ["WORK_TYPE"]        = request.IrTypeName ?? string.Empty,
        ["VILLAGE"]          = request.Village,
        ["LOCATION"]         = request.Location,
        ["CHAINAGE"]         = request.Chainage ?? string.Empty,
        ["ROUTE_NAME"]       = request.RouteName ?? string.Empty,
        ["DRAWING_NUMBER"]   = request.DrawingNumber ?? string.Empty,
        ["CABLE_SIZE"]       = request.CableSize ?? string.Empty,
        ["DRUM_NUMBER"]      = request.DrumNumber ?? string.Empty,
        ["QUANTITY"]         = request.Quantity?.ToString() ?? string.Empty,
        ["QUANTITY_UNIT"]    = request.QuantityUnit ?? string.Empty,
        ["INSPECTION_DATE"]  = request.InspectionDate.ToString("dd/MM/yyyy"),
        ["DATE"]             = request.InspectionDate.ToString("dd/MM/yyyy"),
        ["REMARKS"]          = request.Notes ?? string.Empty,
        ["NOTES"]            = request.Notes ?? string.Empty,
        ["SUBMITTED_BY"]     = submittedByName,
        ["ENGINEER_NAME"]    = submittedByName,
        ["GPS_LAT"]          = request.GpsLatitude?.ToString() ?? string.Empty,
        ["GPS_LNG"]          = request.GpsLongitude?.ToString() ?? string.Empty,
    };

    /// <summary>
    /// Converts a DOCX to PDF using a hidden MS Word instance via late-bound COM Interop
    /// (no Office PIA reference required — Word must be installed on the machine).
    /// Guarded with try/finally to release COM objects and prevent zombie WINWORD.EXE processes.
    /// </summary>
    private static void ConvertDocxToPdf(string docxPath, string pdfPath)
    {
        const int WdFormatPDF = 17;
        object missing = Type.Missing;

        var wordType = Type.GetTypeFromProgID("Word.Application")
            ?? throw new InvalidOperationException("Microsoft Word is not installed on this machine.");

        object? wordApp = null;
        object? documents = null;
        object? document = null;

        try
        {
            wordApp = Activator.CreateInstance(wordType)!;
            wordType.InvokeMember("Visible", System.Reflection.BindingFlags.SetProperty, null, wordApp, [false]);

            documents = wordType.InvokeMember("Documents", System.Reflection.BindingFlags.GetProperty, null, wordApp, null);
            document = documents!.GetType().InvokeMember("Open", System.Reflection.BindingFlags.InvokeMethod, null, documents,
                [docxPath, missing, true]); // FileName, ConfirmConversions, ReadOnly

            document!.GetType().InvokeMember("ExportAsFixedFormat", System.Reflection.BindingFlags.InvokeMethod, null, document,
                [pdfPath, WdFormatPDF]);
        }
        finally
        {
            if (document is not null)
            {
                document.GetType().InvokeMember("Close", System.Reflection.BindingFlags.InvokeMethod, null, document, [false]);
                System.Runtime.InteropServices.Marshal.ReleaseComObject(document);
            }

            if (documents is not null)
                System.Runtime.InteropServices.Marshal.ReleaseComObject(documents);

            if (wordApp is not null)
            {
                wordType.InvokeMember("Quit", System.Reflection.BindingFlags.InvokeMethod, null, wordApp, [false]);
                System.Runtime.InteropServices.Marshal.ReleaseComObject(wordApp);
            }
        }
    }
}
#endif
