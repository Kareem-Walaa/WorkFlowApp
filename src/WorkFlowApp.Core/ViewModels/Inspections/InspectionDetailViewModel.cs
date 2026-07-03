using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WorkFlowApp.Core.Models;
using WorkFlowApp.Core.Services.Interfaces;
using WorkFlowApp.Core.ViewModels.Base;

namespace WorkFlowApp.Core.ViewModels.Inspections;

public partial class InspectionDetailViewModel : BaseViewModel
{
    private readonly IInspectionService _inspectionService;

    public InspectionDetailViewModel(IInspectionService inspectionService)
    {
        _inspectionService = inspectionService;
        BindTitle("Page_RequestDetail");
    }

    // ─── State ────────────────────────────────────────────────────────────
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasRequest))]
    [NotifyPropertyChangedFor(nameof(HasGps))]
    [NotifyPropertyChangedFor(nameof(CanGenerate))]
    private InspectionRequest? _request;

    public ObservableCollection<InspectionPhoto> Photos { get; } = new();

    public bool HasRequest => Request is not null;
    public bool HasGps => Request?.GpsLatitude is not null && Request?.GpsLongitude is not null;
    public bool CanGenerate => Request?.CanGenerateDocument == true;

    // ─── Commands ─────────────────────────────────────────────────────────

    [RelayCommand]
    private async Task LoadAsync(Guid requestId)
    {
        await RunSafeAsync(async () =>
        {
            Request = await _inspectionService.GetRequestByIdAsync(requestId);
            if (Request is null) return;

            Title = Request.DisplayNumber;

            var photos = await _inspectionService.GetPhotosAsync(requestId);
            Photos.Clear();
            foreach (var p in photos)
                Photos.Add(p);
        }, "Loading...");
    }

    // Raised by the View to trigger navigation to TemplatePicker
    public event EventHandler<InspectionRequest>? GenerateDocumentRequested;

    [RelayCommand(CanExecute = nameof(CanGenerate))]
    private void GenerateDocument()
    {
        if (Request is not null)
            GenerateDocumentRequested?.Invoke(this, Request);
    }

    public override async Task InitializeAsync(object? parameter = null)
    {
        if (parameter is Guid id)
            await LoadAsync(id);
    }
}
