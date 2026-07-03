using WorkFlowApp.Core.Constants;
using WorkFlowApp.Core.Models;
using WorkFlowApp.Core.ViewModels.Documents;

namespace WorkFlowApp.App.Views.Admin;

[QueryProperty(nameof(Request), "request")]
public partial class TemplatePickerPage : ContentPage
{
    private readonly TemplatePickerViewModel _vm;

    public InspectionRequest? Request { get; set; }

    public TemplatePickerPage(TemplatePickerViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        BindingContext = vm;

        _vm.GenerateRequested += async (_, args) =>
        {
            await Shell.Current.GoToAsync(
                NavigationRoutes.DocumentGeneration,
                new Dictionary<string, object> { ["args"] = args });
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.InitializeAsync(Request);
    }
}
