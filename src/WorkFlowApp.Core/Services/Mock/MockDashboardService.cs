using WorkFlowApp.Core.Services.Interfaces;

namespace WorkFlowApp.Core.Services.Mock;

public class MockDashboardService : IDashboardService
{
    public Task<DashboardKpi> GetKpiSummaryAsync()
        => Task.FromResult(new DashboardKpi(
            TotalRequests:      20,
            CompletedThisMonth: 7,
            PendingRequests:    5,
            ActiveInspectors:   3));

    public Task<IReadOnlyList<ChartDataPoint>> GetRequestsByVillageAsync()
    {
        var data = new List<ChartDataPoint>
        {
            new("Al-Rawdah",      4),
            new("Al-Khobar",      3),
            new("Dammam East",    3),
            new("Qatif",          2),
            new("Jubail",         2),
            new("Al-Ahsa",        2),
            new("Ras Tanura",     1),
            new("Tarut",          1),
            new("Abu Ali Island", 1),
            new("Al-Hofuf",       1),
        };
        return Task.FromResult<IReadOnlyList<ChartDataPoint>>(data);
    }

    public Task<IReadOnlyList<ChartDataPoint>> GetSubmissionTrendAsync(int days = 30)
    {
        var rng  = new Random(42);
        var data = Enumerable.Range(0, days)
            .Select(i => new ChartDataPoint(
                DateTime.Today.AddDays(i - days + 1).ToString("dd/MM"),
                rng.Next(0, 4)))
            .ToList();

        return Task.FromResult<IReadOnlyList<ChartDataPoint>>(data);
    }
}
