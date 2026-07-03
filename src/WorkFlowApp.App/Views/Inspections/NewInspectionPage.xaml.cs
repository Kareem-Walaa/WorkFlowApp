using WorkFlowApp.Core.Constants;
using WorkFlowApp.Core.ViewModels.Inspections;

namespace WorkFlowApp.App.Views.Inspections;

public partial class NewInspectionPage : ContentPage
{
    private readonly NewInspectionViewModel _vm;

    public NewInspectionPage(NewInspectionViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        BindingContext = vm;

        _vm.SubmitSucceeded     += async (_, _) => await Shell.Current.GoToAsync(NavigationRoutes.InspectionList);
        _vm.GpsCaptureRequested += async (_, _) => await CaptureGpsAsync();
        _vm.TakePhotoRequested  += async (_, _) => await TakePhotoAsync();
        _vm.PickPhotoRequested  += async (_, _) => await PickPhotoAsync();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.InitializeAsync();

        // Detect connectivity
        _vm.IsOffline = Connectivity.Current.NetworkAccess != NetworkAccess.Internet;
        Connectivity.Current.ConnectivityChanged += OnConnectivityChanged;
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        Connectivity.Current.ConnectivityChanged -= OnConnectivityChanged;
    }

    private void OnConnectivityChanged(object? sender, ConnectivityChangedEventArgs e)
        => _vm.IsOffline = e.NetworkAccess != NetworkAccess.Internet;

    // ─── GPS ──────────────────────────────────────────────────────────────

    private async Task CaptureGpsAsync()
    {
        try
        {
            var status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
            if (status != PermissionStatus.Granted)
            {
                await DisplayAlert("Permission Required",
                    "Location permission is required to capture GPS coordinates.", "OK");
                return;
            }

            var location = await Geolocation.Default.GetLastKnownLocationAsync()
                           ?? await Geolocation.Default.GetLocationAsync(
                               new GeolocationRequest(GeolocationAccuracy.Medium, TimeSpan.FromSeconds(10)));

            if (location is not null)
                _vm.SetGpsCoordinates(location.Latitude, location.Longitude);
        }
        catch (Exception ex)
        {
            await DisplayAlert("GPS Error", ex.Message, "OK");
        }
    }

    // ─── Photos ───────────────────────────────────────────────────────────

    private async Task TakePhotoAsync()
    {
        try
        {
            if (!MediaPicker.Default.IsCaptureSupported)
            {
                await DisplayAlert("Not Supported", "Camera is not available on this device.", "OK");
                return;
            }
            var photo = await MediaPicker.Default.CapturePhotoAsync();
            if (photo is not null)
                _vm.AddPhoto(photo.FullPath);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Camera Error", ex.Message, "OK");
        }
    }

    private async Task PickPhotoAsync()
    {
        try
        {
            var photo = await MediaPicker.Default.PickPhotoAsync();
            if (photo is not null)
                _vm.AddPhoto(photo.FullPath);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Gallery Error", ex.Message, "OK");
        }
    }
}
