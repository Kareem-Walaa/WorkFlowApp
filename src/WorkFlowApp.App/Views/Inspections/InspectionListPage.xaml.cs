using WorkFlowApp.Core.Constants;
using WorkFlowApp.Core.Models;
using WorkFlowApp.Core.ViewModels.Inspections;

namespace WorkFlowApp.App.Views.Inspections;

public partial class InspectionListPage : ContentPage
{
    private readonly InspectionListViewModel _vm;

    public InspectionListPage(InspectionListViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        BindingContext = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.InitializeAsync();
        _vm.PropertyChanged += OnVmPropertyChanged;
        _vm.FilterSheetRequested += OnFilterSheetRequested;
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _vm.PropertyChanged -= OnVmPropertyChanged;
        _vm.FilterSheetRequested -= OnFilterSheetRequested;
    }

    // Phone: show a simple action-sheet for status filtering
    private async void OnFilterSheetRequested(object? sender, EventArgs e)
    {
        var options = new[] { "All", "Draft", "Pending Sync", "Submitted", "Generated", "Approved", "Rejected" };
        var choice = await DisplayActionSheet("Filter by Status", "Cancel", null, options);
        if (choice is null || choice == "Cancel") return;
        _vm.FilterByStatusCommand.Execute(choice == "All" ? null : choice.Replace(" ", ""));
    }

    private async void OnVmPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(InspectionListViewModel.SelectedRequest)
            && _vm.SelectedRequest is InspectionRequest req)
        {
            await Shell.Current.GoToAsync(
                $"{NavigationRoutes.InspectionDetail}?id={req.Id}");
            _vm.SelectedRequest = null;
        }
    }
}
