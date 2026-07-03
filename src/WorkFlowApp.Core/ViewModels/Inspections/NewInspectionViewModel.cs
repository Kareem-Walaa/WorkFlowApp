using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WorkFlowApp.Core.Models;
using WorkFlowApp.Core.Services.Interfaces;
using WorkFlowApp.Core.ViewModels.Base;

namespace WorkFlowApp.Core.ViewModels.Inspections;

public partial class NewInspectionViewModel : BaseViewModel
{
    private readonly IInspectionService _inspectionService;
    private readonly IProjectService _projectService;
    private readonly IIrTypeService _irTypeService;
    private readonly IVillageService _villageService;
    private readonly IAuthService _authService;
    private readonly Services.LocalDatabase.LocalDbService? _localDb;

    public NewInspectionViewModel(
        IInspectionService inspectionService,
        IProjectService projectService,
        IIrTypeService irTypeService,
        IVillageService villageService,
        IAuthService authService,
        Services.LocalDatabase.LocalDbService? localDb = null)
    {
        _inspectionService = inspectionService;
        _projectService    = projectService;
        _irTypeService     = irTypeService;
        _villageService    = villageService;
        _authService       = authService;
        _localDb           = localDb;
        BindTitle("Page_NewInspectionRequest");
    }

    // ─── Lookup Collections ───────────────────────────────────────────────
    public ObservableCollection<Project>  Projects  { get; } = new();
    public ObservableCollection<IrType>   IrTypes   { get; } = new();
    public ObservableCollection<Village>  Villages  { get; } = new();
    public ObservableCollection<string>   Units     { get; } =
        new(["m", "km", "pcs", "sets", "rolls", "drums"]);

    // ─── Form Fields ──────────────────────────────────────────────────────

    // Project Info
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SubmitCommand))]
    private Project? _selectedProject;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SubmitCommand))]
    private IrType? _selectedIrType;

    // Location
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SubmitCommand))]
    private Village? _selectedVillage;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SubmitCommand))]
    private string _location = string.Empty;

    [ObservableProperty] private string _chainage    = string.Empty;
    [ObservableProperty] private string _routeName   = string.Empty;

    // Technical
    [ObservableProperty] private string _drawingNumber = string.Empty;
    [ObservableProperty] private string _cableSize     = string.Empty;
    [ObservableProperty] private string _drumNumber    = string.Empty;
    [ObservableProperty] private string _quantityText  = string.Empty;
    [ObservableProperty] private string _selectedUnit  = string.Empty;

    // Schedule
    [ObservableProperty] private DateTime _inspectionDate = DateTime.Today;

    // Notes
    [ObservableProperty] private string _notes = string.Empty;

    // GPS (populated on Android in Phase 3/7)
    [ObservableProperty] private double? _gpsLatitude;
    [ObservableProperty] private double? _gpsLongitude;
    [ObservableProperty] private bool    _hasGps;

    // Connectivity banner
    [ObservableProperty] private bool _isOffline;

    // Photos (Android only)
    public ObservableCollection<string> AttachedPhotos { get; } = new();

    // Field validation errors
    [ObservableProperty] private string _projectError    = string.Empty;
    [ObservableProperty] private string _irTypeError     = string.Empty;
    [ObservableProperty] private string _villageError    = string.Empty;
    [ObservableProperty] private string _locationError   = string.Empty;

    // ─── Submit ───────────────────────────────────────────────────────────

    private bool CanSubmit =>
        SelectedProject is not null &&
        SelectedIrType  is not null &&
        SelectedVillage is not null &&
        !string.IsNullOrWhiteSpace(Location) &&
        !IsBusy;

    public event EventHandler? SubmitSucceeded;

    [RelayCommand(CanExecute = nameof(CanSubmit))]
    private async Task SubmitAsync()
    {
        if (!Validate()) return;

        await RunSafeAsync(async () =>
        {
            var currentUser = await _authService.GetCurrentUserAsync()
                ?? throw new InvalidOperationException("No authenticated user.");

            var request = BuildRequest();
            request.SubmittedBy = currentUser.Id;

            if (IsOffline && _localDb is not null)
            {
                request.Status = Models.Enums.IrStatus.Draft;
                request.IsSynced = false;
                await _localDb.SaveRequestAsync(request);

                foreach (var localPath in AttachedPhotos)
                {
                    await _localDb.SavePhotoAsync(new InspectionPhoto
                    {
                        InspectionRequestId = request.Id,
                        LocalUri = localPath,
                        UploadedBy = currentUser.Id,
                        IsSynced = false,
                    });
                }

                SuccessMessage = "Saved offline. Will sync automatically when connectivity is restored.";
            }
            else
            {
                var saved = await _inspectionService.SubmitRequestAsync(request);

                if (AttachedPhotos.Count > 0)
                    await _inspectionService.UploadPhotosAsync(saved.Id, AttachedPhotos, currentUser.Id);

                SuccessMessage = "Inspection request submitted successfully.";
            }

            SubmitSucceeded?.Invoke(this, EventArgs.Empty);
            ResetForm();
        }, "Submitting...");
    }

    // ─── GPS ──────────────────────────────────────────────────────────────

    /// <summary>Raised so the platform view can trigger GPS permission + capture.</summary>
    public event EventHandler? GpsCaptureRequested;

    [RelayCommand]
    private void CaptureGps() => GpsCaptureRequested?.Invoke(this, EventArgs.Empty);

    public void SetGpsCoordinates(double lat, double lon)
    {
        GpsLatitude  = lat;
        GpsLongitude = lon;
        HasGps       = true;
    }

    // ─── Photos ───────────────────────────────────────────────────────────

    /// <summary>Raised so the platform view handles MediaPicker.</summary>
    public event EventHandler? TakePhotoRequested;
    public event EventHandler? PickPhotoRequested;

    [RelayCommand]
    private void TakePhoto() => TakePhotoRequested?.Invoke(this, EventArgs.Empty);

    [RelayCommand]
    private void PickPhoto() => PickPhotoRequested?.Invoke(this, EventArgs.Empty);

    [RelayCommand]
    private void RemovePhoto(string uri) => AttachedPhotos.Remove(uri);

    public void AddPhoto(string localUri)
    {
        if (!string.IsNullOrEmpty(localUri))
            AttachedPhotos.Add(localUri);
    }

    [RelayCommand]
    private void ResetForm()
    {
        SelectedProject  = null;
        SelectedIrType   = null;
        SelectedVillage  = null;
        Location         = string.Empty;
        Chainage         = string.Empty;
        RouteName        = string.Empty;
        DrawingNumber    = string.Empty;
        CableSize        = string.Empty;
        DrumNumber       = string.Empty;
        QuantityText     = string.Empty;
        SelectedUnit     = string.Empty;
        InspectionDate   = DateTime.Today;
        Notes            = string.Empty;
        GpsLatitude      = null;
        GpsLongitude     = null;
        HasGps           = false;
        AttachedPhotos.Clear();
        ClearValidationErrors();
        ClearMessages();
    }

    // ─── Lifecycle ────────────────────────────────────────────────────────

    public override async Task InitializeAsync(object? parameter = null)
    {
        await RunSafeAsync(async () =>
        {
            var projects = await _projectService.GetActiveProjectsAsync();
            var irTypes  = await _irTypeService.GetActiveIrTypesAsync();
            var villages = await _villageService.GetAllVillagesAsync();

            Projects.Clear();
            foreach (var p in projects) Projects.Add(p);

            IrTypes.Clear();
            foreach (var t in irTypes) IrTypes.Add(t);

            Villages.Clear();
            foreach (var v in villages) Villages.Add(v);
        }, "Loading...");
    }

    // ─── Helpers ──────────────────────────────────────────────────────────

    private bool Validate()
    {
        ClearValidationErrors();
        bool valid = true;

        if (SelectedProject is null)  { ProjectError  = "Project is required.";  valid = false; }
        if (SelectedIrType  is null)  { IrTypeError   = "IR Type is required.";  valid = false; }
        if (SelectedVillage is null)  { VillageError  = "Village is required.";  valid = false; }
        if (string.IsNullOrWhiteSpace(Location)) { LocationError = "Location is required."; valid = false; }

        return valid;
    }

    private void ClearValidationErrors()
    {
        ProjectError  = string.Empty;
        IrTypeError   = string.Empty;
        VillageError  = string.Empty;
        LocationError = string.Empty;
    }

    private InspectionRequest BuildRequest()
    {
        decimal.TryParse(QuantityText, out var qty);

        return new InspectionRequest
        {
            ProjectId      = SelectedProject!.Id,
            IrTypeId       = SelectedIrType!.Id,
            Village        = SelectedVillage!.Name,
            Location       = Location.Trim(),
            Chainage       = string.IsNullOrWhiteSpace(Chainage)     ? null : Chainage.Trim(),
            RouteName      = string.IsNullOrWhiteSpace(RouteName)    ? null : RouteName.Trim(),
            DrawingNumber  = string.IsNullOrWhiteSpace(DrawingNumber) ? null : DrawingNumber.Trim(),
            CableSize      = string.IsNullOrWhiteSpace(CableSize)    ? null : CableSize.Trim(),
            DrumNumber     = string.IsNullOrWhiteSpace(DrumNumber)   ? null : DrumNumber.Trim(),
            Quantity       = qty > 0 ? qty : null,
            QuantityUnit   = string.IsNullOrWhiteSpace(SelectedUnit) ? null : SelectedUnit,
            InspectionDate = DateOnly.FromDateTime(InspectionDate),
            Notes          = string.IsNullOrWhiteSpace(Notes)        ? null : Notes.Trim(),
            GpsLatitude    = GpsLatitude,
            GpsLongitude   = GpsLongitude,
        };
    }
}
