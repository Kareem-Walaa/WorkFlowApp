using WorkFlowApp.Core.ViewModels.Admin;

namespace WorkFlowApp.App.Views.Admin;

public partial class ProjectManagementPage : ContentPage
{
    private readonly ProjectManagementViewModel _vm;

    public ProjectManagementPage(ProjectManagementViewModel vm)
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
