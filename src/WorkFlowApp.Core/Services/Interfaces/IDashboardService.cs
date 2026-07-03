namespace WorkFlowApp.Core.Services.Interfaces;

/// <summary>KPI summary for the dashboard.</summary>
public record DashboardKpi(
    int TotalRequests,
    int CompletedThisMonth,
    int PendingRequests,
    int ActiveInspectors
);

/// <summary>A single data point for a chart series.</summary>
public record ChartDataPoint(string Label, int Value);

/// <summary>
/// Dashboard metrics and chart data.
/// Implemented by MockDashboardService (Phase 4) and SupabaseDashboardService (Phase 6).
/// </summary>
public interface IDashboardService
{
    Task<DashboardKpi> GetKpiSummaryAsync();
    Task<IReadOnlyList<ChartDataPoint>> GetRequestsByVillageAsync();
    Task<IReadOnlyList<ChartDataPoint>> GetSubmissionTrendAsync(int days = 30);
}
