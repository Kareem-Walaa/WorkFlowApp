using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WorkFlowApp.Core.Models;
using WorkFlowApp.Core.Models.Enums;
using WorkFlowApp.Core.Services.Interfaces;
using WorkFlowApp.Core.ViewModels.Base;

namespace WorkFlowApp.Core.ViewModels.Inspections;

public partial class InspectionListViewModel : BaseViewModel
{
    private readonly IInspectionService _inspectionService;
    private readonly Services.LocalDatabase.LocalDbService? _localDb;
    private IDisposable? _realtimeSubscription;

    public InspectionListViewModel(IInspectionService inspectionService, Services.LocalDatabase.LocalDbService? localDb = null)
    {
        _inspectionService = inspectionService;
        _localDb = localDb;
        BindTitle("Page_InspectionRequests");
    }

    // ─── Observable Collections ───────────────────────────────────────────
    public ObservableCollection<InspectionRequest> Requests { get; } = new();

    // ─── Filter Properties ────────────────────────────────────────────────
    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private IrStatus? _selectedStatus;
    [ObservableProperty] private Guid? _selectedProjectId;
    [ObservableProperty] private Guid? _selectedIrTypeId;
    [ObservableProperty] private string? _selectedVillage;
    [ObservableProperty] private DateOnly? _dateFrom;
    [ObservableProperty] private DateOnly? _dateTo;

    // ─── Selection ────────────────────────────────────────────────────────
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedRequest))]
    private InspectionRequest? _selectedRequest;

    public bool HasSelectedRequest => SelectedRequest is not null;

    // ─── Status filter chips (null = All) ─────────────────────────────────
    public IrStatus?[] StatusFilters { get; } =
        [null, IrStatus.Draft, IrStatus.PendingSync, IrStatus.Submitted,
         IrStatus.Generated, IrStatus.Approved, IrStatus.Rejected];

    // ─── Commands ─────────────────────────────────────────────────────────

    [RelayCommand]
    private async Task LoadRequestsAsync()
    {
        await RunSafeAsync(async () =>
        {
            var filter = BuildFilter();
            var results = await _inspectionService.GetRequestsAsync(filter);

            Requests.Clear();
            foreach (var r in results)
                Requests.Add(r);

            // Merge locally-queued (not-yet-synced) offline records so the user can
            // see their Draft/PendingSync submissions before connectivity is restored.
            if (_localDb is not null)
            {
                var pending = await _localDb.GetPendingRequestsAsync();
                foreach (var p in pending)
                    Requests.Insert(0, p);
            }
        }, "Loading requests...");
    }

    [RelayCommand]
    private async Task SearchAsync() => await LoadRequestsAsync();

    [RelayCommand]
    private void ClearFilters()
    {
        SearchText = string.Empty;
        SelectedStatus = null;
        SelectedProjectId = null;
        SelectedIrTypeId = null;
        SelectedVillage = null;
        DateFrom = null;
        DateTo = null;
        _ = LoadRequestsAsync();
    }

    [RelayCommand]
    private void SelectRequest(InspectionRequest request)
    {
        SelectedRequest = request;
    }

    /// <summary>Sets a status filter from a string chip label (phone chip strip).</summary>
    [RelayCommand]
    private void FilterByStatus(string statusName)
    {
        SelectedStatus = Enum.TryParse<IrStatus>(statusName, out var s) ? s : null;
    }

    /// <summary>Raised when the phone filter sheet button is tapped; handled in code-behind.</summary>
    public event EventHandler? FilterSheetRequested;

    [RelayCommand]
    private void ToggleFilterSheet() => FilterSheetRequested?.Invoke(this, EventArgs.Empty);

    // ─── Realtime ─────────────────────────────────────────────────────────

    private async Task SubscribeRealtimeAsync()
    {
        try
        {
            _realtimeSubscription = await _inspectionService.SubscribeToChangesAsync(OnRequestChanged);
        }
        catch (Exception)
        {
            // Realtime is a nice-to-have (live status updates); the list still
            // works via LoadRequestsAsync if the websocket connection fails
            // (e.g. no network, Realtime not reachable). Don't let it take down the page.
        }
    }

    private void OnRequestChanged(InspectionRequest changed)
    {
        var existing = Requests.FirstOrDefault(r => r.Id == changed.Id);
        if (existing is not null)
        {
            var idx = Requests.IndexOf(existing);
            Requests[idx] = changed;
        }
        else
        {
            Requests.Insert(0, changed);
        }
    }

    // ─── Lifecycle ────────────────────────────────────────────────────────

    public override async Task InitializeAsync(object? parameter = null)
    {
        await LoadRequestsAsync();
        await SubscribeRealtimeAsync();
    }

    public void Dispose()
    {
        _realtimeSubscription?.Dispose();
    }

    // ─── Helpers ──────────────────────────────────────────────────────────

    private InspectionFilter BuildFilter() => new(
        SearchText: string.IsNullOrWhiteSpace(SearchText) ? null : SearchText.Trim(),
        Status: SelectedStatus,
        ProjectId: SelectedProjectId,
        IrTypeId: SelectedIrTypeId,
        Village: SelectedVillage,
        DateFrom: DateFrom,
        DateTo: DateTo
    );

    partial void OnSearchTextChanged(string value)
    {
        // Auto-search after clearing the box
        if (string.IsNullOrEmpty(value))
            _ = LoadRequestsAsync();
    }

    partial void OnSelectedStatusChanged(IrStatus? value) => _ = LoadRequestsAsync();
}
