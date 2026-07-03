using WorkFlowApp.Core.ViewModels.Admin;

namespace WorkFlowApp.App.Views.Admin;

public partial class UserManagementPage : ContentPage
{
    private readonly UserManagementViewModel _vm;

    public UserManagementPage(UserManagementViewModel vm)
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
