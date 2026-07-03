using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WorkFlowApp.Core.Services.Interfaces;
using WorkFlowApp.Core.ViewModels.Base;

namespace WorkFlowApp.Core.ViewModels.Dashboard;

public partial class DashboardViewModel : BaseViewModel
{
    private readonly IDashboardService _dashboardService;

    public DashboardViewModel(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
        BindTitle("Page_Dashboard");
    }

    // ─── KPI Cards ────────────────────────────────────────────────────────
    [ObservableProperty] private int _totalRequests;
    [ObservableProperty] private int _completedThisMonth;
    [ObservableProperty] private int _pendingRequests;
    [ObservableProperty] private int _activeInspectors;

    // ─── Chart Data ───────────────────────────────────────────────────────
    public ObservableCollection<ChartDataPoint> RequestsByVillage { get; } = new();
    public ObservableCollection<ChartDataPoint> SubmissionTrend   { get; } = new();

    // ─── Commands ─────────────────────────────────────────────────────────

    [RelayCommand]
    private async Task LoadAsync()
    {
        await RunSafeAsync(async () =>
        {
            var kpi     = await _dashboardService.GetKpiSummaryAsync();
            var byVill  = await _dashboardService.GetRequestsByVillageAsync();
            var trend   = await _dashboardService.GetSubmissionTrendAsync(30);

            TotalRequests      = kpi.TotalRequests;
            CompletedThisMonth = kpi.CompletedThisMonth;
            PendingRequests    = kpi.PendingRequests;
            ActiveInspectors   = kpi.ActiveInspectors;

            RequestsByVillage.Clear();
            foreach (var p in byVill)  RequestsByVillage.Add(p);

            SubmissionTrend.Clear();
            foreach (var p in trend)   SubmissionTrend.Add(p);
        }, "Loading dashboard...");
    }

    [RelayCommand]
    private async Task RefreshAsync() => await LoadAsync();

    public override async Task InitializeAsync(object? parameter = null) => await LoadAsync();
}
