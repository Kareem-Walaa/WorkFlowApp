using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Reflection;
using Syncfusion.Maui.Core.Hosting;
using WorkFlowApp.Core.Services.Interfaces;
using WorkFlowApp.Core.Services.Mock;

namespace WorkFlowApp.App;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();

        builder
            .UseMauiApp<App>()
            .ConfigureSyncfusionCore()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf",  "AppRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "AppSemiBold");
                // Alias for Bold (uses Semibold as fallback)
                fonts.AddFont("OpenSans-Semibold.ttf", "AppBold");
                fonts.AddFont("FluentSystemIcons-Regular.ttf", "FluentIcons");
            });

        // ─── Configuration (appsettings.json embedded resource) ───────────
        var assembly = Assembly.GetExecutingAssembly();
        using var stream = assembly.GetManifestResourceStream("WorkFlowApp.App.appsettings.json");
        if (stream is not null)
        {
            var config = new ConfigurationBuilder()
                .AddJsonStream(stream)
                .Build();
            builder.Configuration.AddConfiguration(config);
        }

        // ─── Register Services ────────────────────────────────────────────
        builder.Services.AddSingleton<ILocalizationService, Services.LocalizationService>();
        RegisterCoreServices(builder.Services);

#if WINDOWS
        RegisterWindowsServices(builder.Services);
#endif

#if ANDROID
        RegisterAndroidServices(builder.Services);
#endif

#if DEBUG
        builder.Logging.AddDebug();
#endif
        RegisterSupabaseClient(builder.Services, builder.Configuration);
        RegisterSupabaseServices(builder.Services);

        return builder.Build();
    }

    private static void RegisterSupabaseClient(IServiceCollection services, IConfiguration configuration)
    {
        var url    = configuration[Core.Constants.AppConstants.SupabaseUrlKey]
                     ?? throw new InvalidOperationException("Supabase:Url is not configured (see appsettings.json).");
        var anonKey = configuration[Core.Constants.AppConstants.SupabaseAnonKeyKey]
                     ?? throw new InvalidOperationException("Supabase:AnonKey is not configured (see appsettings.json).");

        services.AddSingleton(_ => new global::Supabase.Client(
            url,
            anonKey,
            new global::Supabase.SupabaseOptions
            {
                AutoConnectRealtime = true,
            }));
    }

    private static void RegisterCoreServices(IServiceCollection services)
    {
        // ─── ViewModels ──────────────────────────────────────────────
        services.AddTransient<Core.ViewModels.Auth.LoginViewModel>();
        services.AddTransient<Core.ViewModels.Auth.SignUpViewModel>();
        services.AddTransient<Core.ViewModels.Inspections.InspectionListViewModel>();
        services.AddTransient<Core.ViewModels.Inspections.InspectionDetailViewModel>();
        services.AddTransient<Core.ViewModels.Inspections.NewInspectionViewModel>();
        services.AddTransient<Core.ViewModels.Dashboard.DashboardViewModel>();
        services.AddTransient<Core.ViewModels.Settings.SettingsViewModel>();
        services.AddTransient<Core.ViewModels.Admin.UserManagementViewModel>();
        services.AddTransient<Core.ViewModels.Admin.ProjectManagementViewModel>();
        services.AddTransient<Core.ViewModels.Admin.IrTypeManagementViewModel>();
        services.AddTransient<Core.ViewModels.Documents.TemplatePickerViewModel>();
        services.AddTransient<Core.ViewModels.Documents.DocumentGenerationViewModel>();

        // ─── Views ───────────────────────────────────────────────────
        services.AddTransient<Views.Auth.LoginPage>();
        services.AddTransient<Views.Auth.SignUpPage>();
        services.AddTransient<Views.Inspections.InspectionListPage>();
        services.AddTransient<Views.Inspections.InspectionDetailPage>();
        services.AddTransient<Views.Inspections.NewInspectionPage>();
        services.AddTransient<Views.Dashboard.DashboardPage>();
        services.AddTransient<Views.Settings.SettingsPage>();
        services.AddTransient<Views.Admin.UserManagementPage>();
        services.AddTransient<Views.Admin.ProjectManagementPage>();
        services.AddTransient<Views.Admin.IrTypeManagementPage>();
        services.AddTransient<Views.Admin.TemplatePickerPage>();
        services.AddTransient<Views.Admin.DocumentGenerationPage>();

        // ─── Shell ───────────────────────────────────────────────────
        services.AddSingleton<AppShell>();
    }

    /// <summary>Kept for offline UI development without a live Supabase connection.</summary>
    private static void RegisterMockServices(IServiceCollection services)
    {
        services.AddSingleton<MockUserDirectory>();
        services.AddSingleton<IAuthService,             MockAuthService>();
        services.AddSingleton<IInspectionService,       MockInspectionService>();
        services.AddSingleton<IProjectService,          MockProjectService>();
        services.AddSingleton<IIrTypeService,           MockIrTypeService>();
        services.AddSingleton<IVillageService,          MockVillageService>();
        services.AddSingleton<ITemplateService,         MockTemplateService>();
        services.AddSingleton<IDashboardService,        MockDashboardService>();
        services.AddSingleton<IUserManagementService,   MockUserManagementService>();
    }

    private static void RegisterSupabaseServices(IServiceCollection services)
    {
        services.AddSingleton<IAuthService,             Core.Services.Supabase.SupabaseAuthService>();
        services.AddSingleton<IStorageService,          Core.Services.Supabase.SupabaseStorageService>();
        services.AddSingleton<IInspectionService,       Core.Services.Supabase.SupabaseInspectionService>();
        services.AddSingleton<IProjectService,          Core.Services.Supabase.SupabaseProjectService>();
        services.AddSingleton<IIrTypeService,           Core.Services.Supabase.SupabaseIrTypeService>();
        services.AddSingleton<IVillageService,          Core.Services.Supabase.SupabaseVillageService>();
        services.AddSingleton<ITemplateService,         Core.Services.Supabase.SupabaseTemplateService>();
        services.AddSingleton<IDashboardService,        Core.Services.Supabase.SupabaseDashboardService>();
        services.AddSingleton<IUserManagementService,   Core.Services.Supabase.SupabaseUserManagementService>();
    }

#if WINDOWS
    private static void RegisterWindowsServices(IServiceCollection services)
    {
        services.AddTransient<IDocumentService, Services.Platform.DocumentGenerationService>();
        services.AddTransient<IExportService,   Services.Platform.ExcelExportService>();
    }
#endif

#if ANDROID
    private static void RegisterAndroidServices(IServiceCollection services)
    {
        services.AddSingleton(_ =>
        {
            var dbPath = Path.Combine(FileSystem.AppDataDirectory, Core.Constants.AppConstants.LocalDbFileName);
            return new Core.Services.LocalDatabase.LocalDbService(dbPath);
        });
        services.AddSingleton<ISyncService, Core.Services.LocalDatabase.SyncService>();

        // CameraService, FcmNotificationService registered here (Phase 9)
    }
#endif
}
