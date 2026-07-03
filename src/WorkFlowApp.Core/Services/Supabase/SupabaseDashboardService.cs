using SupabaseClient = global::Supabase.Client;
using WorkFlowApp.Core.Models;
using WorkFlowApp.Core.Models.Enums;
using WorkFlowApp.Core.Services.Interfaces;

namespace WorkFlowApp.Core.Services.Supabase;

/// <summary>
/// Computes dashboard KPIs and chart data by aggregating rows client-side.
/// No Postgres aggregate RPCs exist yet in the schema — this is the simplest
/// correct approach until/unless server-side aggregation functions are added.
/// </summary>
public class SupabaseDashboardService : IDashboardService
{
    private readonly SupabaseClient _client;

    public SupabaseDashboardService(SupabaseClient client)
    {
        _client = client;
    }

    public async Task<DashboardKpi> GetKpiSummaryAsync()
    {
        var requests = await GetActiveRequestsAsync();
        var now = DateTime.UtcNow;

        var totalRequests = requests.Count;
        var completedThisMonth = requests.Count(r =>
            r.Status == IrStatus.Generated &&
            r.UpdatedAt.Year == now.Year && r.UpdatedAt.Month == now.Month);
        var pendingRequests = requests.Count(r => r.Status is IrStatus.Draft or IrStatus.PendingSync or IrStatus.Submitted);

        var profiles = await _client.From<UserProfile>()
            .Where(p => p.ApprovalStatus == ApprovalStatus.Approved)
            .Get();
        var activeInspectors = profiles.Models.Count(p => p.Role == UserRole.Inspector && p.IsActive);

        return new DashboardKpi(totalRequests, completedThisMonth, pendingRequests, activeInspectors);
    }

    public async Task<IReadOnlyList<ChartDataPoint>> GetRequestsByVillageAsync()
    {
        var requests = await GetActiveRequestsAsync();
        return requests
            .GroupBy(r => r.Village)
            .Select(g => new ChartDataPoint(g.Key, g.Count()))
            .OrderByDescending(p => p.Value)
            .ToList();
    }

    public async Task<IReadOnlyList<ChartDataPoint>> GetSubmissionTrendAsync(int days = 30)
    {
        var since = DateTime.UtcNow.Date.AddDays(-days + 1);
        var response = await _client.From<InspectionRequest>()
            .Filter(r => r.CreatedAt, Postgrest.Constants.Operator.GreaterThanOrEqual, since.ToString("O"))
            .Get();

        var byDay = response.Models
            .GroupBy(r => r.CreatedAt.Date)
            .ToDictionary(g => g.Key, g => g.Count());

        return Enumerable.Range(0, days)
            .Select(i =>
            {
                var day = since.AddDays(i);
                return new ChartDataPoint(day.ToString("dd/MM"), byDay.GetValueOrDefault(day, 0));
            })
            .ToList();
    }

    private async Task<List<InspectionRequest>> GetActiveRequestsAsync()
    {
        var response = await _client.From<InspectionRequest>()
            .Filter(r => r.DeletedAt, Postgrest.Constants.Operator.Is, null as string)
            .Get();
        return response.Models;
    }
}
