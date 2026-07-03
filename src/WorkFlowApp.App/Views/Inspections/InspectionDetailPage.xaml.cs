using WorkFlowApp.Core.Constants;
using WorkFlowApp.Core.ViewModels.Inspections;

namespace WorkFlowApp.App.Views.Inspections;

[QueryProperty(nameof(RequestId), "id")]
public partial class InspectionDetailPage : ContentPage
{
    private readonly InspectionDetailViewModel _vm;

    public string? RequestId { get; set; }

    public InspectionDetailPage(InspectionDetailViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        BindingContext = vm;

        _vm.GenerateDocumentRequested += async (_, request) =>
        {
            await Shell.Current.GoToAsync(
                $"{NavigationRoutes.TemplatePicker}",
                new Dictionary<string, object> { ["request"] = request });
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (Guid.TryParse(RequestId, out var id))
            await _vm.InitializeAsync(id);
    }
}
