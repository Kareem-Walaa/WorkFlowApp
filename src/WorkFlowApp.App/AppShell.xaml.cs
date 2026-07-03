using WorkFlowApp.Core.Constants;
using WorkFlowApp.Core.Services.Interfaces;
using WorkFlowApp.App.Views.Inspections;
using WorkFlowApp.App.Views.Admin;

namespace WorkFlowApp.App;

public partial class AppShell : Shell
{
    private readonly IAuthService _authService;

    public AppShell(IAuthService authService)
    {
        InitializeComponent();
        _authService = authService;

        // Push-navigation routes (not in the tab bar)
        Routing.RegisterRoute(NavigationRoutes.InspectionDetail,   typeof(InspectionDetailPage));
        Routing.RegisterRoute(NavigationRoutes.TemplatePicker,     typeof(TemplatePickerPage));
        Routing.RegisterRoute(NavigationRoutes.DocumentGeneration, typeof(DocumentGenerationPage));
        Routing.RegisterRoute(NavigationRoutes.SignUp,             typeof(Views.Auth.SignUpPage));

        Navigating += OnShellNavigating;
    }

    /// <summary>
    /// Blocks navigation into the tabbed app content ("//Shell/...") unless the
    /// user is authenticated — the only ways in are the Login and SignUp pages.
    /// </summary>
    private async void OnShellNavigating(object? sender, ShellNavigatingEventArgs e)
    {
        var target = e.Target.Location.OriginalString;
        var enteringMainShell = target.Contains("/Shell/", StringComparison.OrdinalIgnoreCase)
                                 || target.EndsWith("/Shell", StringComparison.OrdinalIgnoreCase);

        if (!enteringMainShell) return;

        if (!await _authService.IsAuthenticatedAsync())
        {
            e.Cancel();
            await GoToAsync(NavigationRoutes.Login);
        }
    }

    /// <summary>
    /// Show/hide Admin tab based on role.
    /// </summary>
    public void ApplyRoleVisibility(bool isAdmin)
    {
        AdminTab.IsVisible = isAdmin;
    }
}
