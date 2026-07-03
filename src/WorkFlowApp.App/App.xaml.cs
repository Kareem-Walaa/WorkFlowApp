using WorkFlowApp.Core.Constants;
using WorkFlowApp.Core.Services.Interfaces;
using WorkFlowApp.Core.Services.Localization;

namespace WorkFlowApp.App;

public partial class App : Application
{
    private readonly AppShell _shell;
    private readonly ILocalizationService _localizationService;
    private readonly IAuthService _authService;
    private readonly global::Supabase.Client _supabaseClient;
#if ANDROID
    private readonly Core.Services.LocalDatabase.LocalDbService _localDb;
    private readonly ISyncService _syncService;

    public App(AppShell shell, ILocalizationService localizationService, IAuthService authService, global::Supabase.Client supabaseClient,
        Core.Services.LocalDatabase.LocalDbService localDb, ISyncService syncService)
    {
        InitializeComponent();
        _shell = shell;
        _localizationService = localizationService;
        _authService = authService;
        _supabaseClient = supabaseClient;
        _localDb = localDb;
        _syncService = syncService;
    }
#else
    public App(AppShell shell, ILocalizationService localizationService, IAuthService authService, global::Supabase.Client supabaseClient)
    {
        InitializeComponent();
        _shell = shell;
        _localizationService = localizationService;
        _authService = authService;
        _supabaseClient = supabaseClient;
    }
#endif

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var window = new Window(_shell);

#if WINDOWS
        // Reserves space for the OS caption buttons (minimize/maximize/close) so
        // app content no longer renders underneath them. Colors come from the
        // implicit TitleBar style in Styles.xaml. Explicitly setting Icon claims
        // the leading slot MAUI's Shell/NavigationView chrome otherwise renders
        // its own (unsuppressable) pane-toggle button into.
        window.TitleBar = new TitleBar
        {
            Title = LocalizationResourceManager.Instance["Nav_AppTitle"],
            Icon = "titlebaricon.png",
        };
#endif

        _localizationService.RestorePersistedLanguage();
        _ = InitializeAndRestoreSessionAsync();

#if ANDROID
        _ = InitializeOfflineSyncAsync();
        Connectivity.Current.ConnectivityChanged += OnConnectivityChanged;
#endif

        return window;
    }

#if ANDROID
    private async Task InitializeOfflineSyncAsync()
    {
        await _localDb.InitializeAsync();

        if (Connectivity.Current.NetworkAccess == NetworkAccess.Internet)
            await _syncService.DrainQueueAsync();
    }

    private async void OnConnectivityChanged(object? sender, ConnectivityChangedEventArgs e)
    {
        if (e.NetworkAccess == NetworkAccess.Internet)
            await _syncService.DrainQueueAsync();
    }
#endif

    /// <summary>
    /// Initializes Supabase, then attempts to restore a prior session. If a valid,
    /// approved session is restored, skips Login and goes straight to the tabbed
    /// app content; otherwise the user stays on the Login page (the Shell's
    /// mandatory default route).
    /// </summary>
    private async Task InitializeAndRestoreSessionAsync()
    {
        try
        {
            await _supabaseClient.InitializeAsync();
            await _authService.RestoreSessionAsync();

            if (await _authService.IsAuthenticatedAsync())
            {
                var user = await _authService.GetCurrentUserAsync();
                _shell.ApplyRoleVisibility(user?.IsAdmin ?? false);
                await _shell.GoToAsync(NavigationRoutes.InspectionList);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Supabase initialization/session restore failed: {ex.Message}");
        }
    }
}
