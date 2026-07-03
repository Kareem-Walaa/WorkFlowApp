#if WINDOWS
using ClosedXML.Excel;
using SupabaseClient = global::Supabase.Client;
using WorkFlowApp.Core.Models;
using WorkFlowApp.Core.Services.Interfaces;

namespace WorkFlowApp.App.Services.Platform;

/// <summary>
/// Windows-only Excel/CSV export. Mirrors the columns of the legacy LOG.xlsx register
/// (DOC_NUMBER, VILLAGE, WORK_TYPE, ROUTE_NAME, QUANTITY, INSPECTION_DATE, SUBMITTED_BY, GENERATED_AT).
/// </summary>
public class ExcelExportService : IExportService
{
    private readonly IInspectionService _inspectionService;
    private readonly IAuthService _authService;
    private readonly SupabaseClient _client;

    public ExcelExportService(IInspectionService inspectionService, IAuthService authService, SupabaseClient client)
    {
        _inspectionService = inspectionService;
        _authService = authService;
        _client = client;
    }

    public async Task ExportToExcelAsync(string exportType, object? filters, string outputPath)
    {
        var requests = await ResolveRequestsAsync(exportType, filters as InspectionFilter);

        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Export");

        string[] headers = ["DOC_NUMBER", "VILLAGE", "WORK_TYPE", "ROUTE_NAME", "QUANTITY", "INSPECTION_DATE", "SUBMITTED_BY", "GENERATED_AT"];
        for (int i = 0; i < headers.Length; i++)
            sheet.Cell(1, i + 1).Value = headers[i];

        int row = 2;
        foreach (var r in requests)
        {
            sheet.Cell(row, 1).Value = r.DisplayNumber;
            sheet.Cell(row, 2).Value = r.Village;
            sheet.Cell(row, 3).Value = r.IrTypeName ?? string.Empty;
            sheet.Cell(row, 4).Value = r.RouteName ?? string.Empty;
            sheet.Cell(row, 5).Value = r.Quantity?.ToString() ?? string.Empty;
            sheet.Cell(row, 6).Value = r.InspectionDate.ToString("yyyy-MM-dd");
            sheet.Cell(row, 7).Value = r.SubmittedByName ?? string.Empty;
            sheet.Cell(row, 8).Value = r.UpdatedAt.ToString("yyyy-MM-dd HH:mm");
            row++;
        }

        sheet.Columns().AdjustToContents();
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
        workbook.SaveAs(outputPath);

        await LogExportAsync(exportType, requests.Count, "xlsx");
    }

    public async Task ExportToCsvAsync(string exportType, object? filters, string outputPath)
    {
        var requests = await ResolveRequestsAsync(exportType, filters as InspectionFilter);

        Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
        await using var writer = new StreamWriter(outputPath);
        await writer.WriteLineAsync("DOC_NUMBER,VILLAGE,WORK_TYPE,ROUTE_NAME,QUANTITY,INSPECTION_DATE,SUBMITTED_BY,GENERATED_AT");

        foreach (var r in requests)
        {
            var line = string.Join(",",
                CsvEscape(r.DisplayNumber),
                CsvEscape(r.Village),
                CsvEscape(r.IrTypeName ?? string.Empty),
                CsvEscape(r.RouteName ?? string.Empty),
                CsvEscape(r.Quantity?.ToString() ?? string.Empty),
                CsvEscape(r.InspectionDate.ToString("yyyy-MM-dd")),
                CsvEscape(r.SubmittedByName ?? string.Empty),
                CsvEscape(r.UpdatedAt.ToString("yyyy-MM-dd HH:mm")));
            await writer.WriteLineAsync(line);
        }

        await LogExportAsync(exportType, requests.Count, "csv");
    }

    private static string CsvEscape(string value) =>
        value.Contains(',') || value.Contains('"')
            ? $"\"{value.Replace("\"", "\"\"")}\""
            : value;

    /// <summary>Resolves the record set for one of the FR-EXP-02 predefined export types, or a custom filter.</summary>
    private async Task<IReadOnlyList<InspectionRequest>> ResolveRequestsAsync(string exportType, InspectionFilter? filters)
    {
        filters ??= new InspectionFilter();

        var filter = exportType is "GeneratedByVillage" or "GeneratedByIrType"
            ? filters with { Status = Core.Models.Enums.IrStatus.Generated }
            : filters;

        return await _inspectionService.GetRequestsAsync(filter);
    }

    private async Task LogExportAsync(string exportType, int rowCount, string fileFormat)
    {
        var currentUser = await _authService.GetCurrentUserAsync();
        if (currentUser is null) return;

        await _client.From<ExportLog>().Insert(new ExportLog
        {
            ExportType  = exportType,
            RowCount    = rowCount,
            FileFormat  = fileFormat,
            ExportedBy  = currentUser.Id,
        });
    }
}
#endif
