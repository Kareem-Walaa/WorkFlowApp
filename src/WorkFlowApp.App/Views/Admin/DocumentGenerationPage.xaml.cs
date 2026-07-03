using WorkFlowApp.Core.Models;
using WorkFlowApp.Core.ViewModels.Documents;

namespace WorkFlowApp.App.Views.Admin;

[QueryProperty(nameof(Args), "args")]
public partial class DocumentGenerationPage : ContentPage
{
    private readonly DocumentGenerationViewModel _vm;

    public (InspectionRequest request, DocumentTemplate template)? Args { get; set; }

    public DocumentGenerationPage(DocumentGenerationViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        BindingContext = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (Args.HasValue)
            await _vm.InitializeAsync(Args.Value);
    }
}
