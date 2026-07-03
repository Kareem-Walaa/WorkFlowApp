using WorkFlowApp.Core.ViewModels.Admin;

namespace WorkFlowApp.App.Views.Admin;

public partial class IrTypeManagementPage : ContentPage
{
    private readonly IrTypeManagementViewModel _vm;

    public IrTypeManagementPage(IrTypeManagementViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        BindingContext = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.InitializeAsync();
    }
}
