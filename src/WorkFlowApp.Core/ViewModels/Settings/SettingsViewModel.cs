using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WorkFlowApp.Core.Models;
using WorkFlowApp.Core.Services.Interfaces;
using WorkFlowApp.Core.ViewModels.Base;

namespace WorkFlowApp.Core.ViewModels.Settings;

public partial class SettingsViewModel : BaseViewModel
{
    private readonly IAuthService _authService;
    private readonly ILocalizationService _localizationService;

    public SettingsViewModel(IAuthService authService, ILocalizationService localizationService)
    {
        _authService = authService;
        _localizationService = localizationService;
        BindTitle("Page_Settings");
        SelectedLanguage = _localizationService.CurrentLanguage;
    }

    // ─── Profile ──────────────────────────────────────────────────────────
    [ObservableProperty] private UserProfile? _currentUser;

    // ─── Preferences ──────────────────────────────────────────────────────
    [ObservableProperty] private bool   _notificationsEnabled = true;
    [ObservableProperty] private string _selectedLanguage     = "en";
    [ObservableProperty] private string _selectedTheme        = "system";

    public bool IsArabic   => SelectedLanguage == "ar";
    public bool IsEnglish  => SelectedLanguage == "en";

    public bool IsLightTheme  => SelectedTheme == "light";
    public bool IsDarkTheme   => SelectedTheme == "dark";
    public bool IsSystemTheme => SelectedTheme == "system";

    // ─── Commands ─────────────────────────────────────────────────────────

    [RelayCommand]
    private void SetLanguage(string lang)
    {
        SelectedLanguage = lang;
        OnPropertyChanged(nameof(IsArabic));
        OnPropertyChanged(nameof(IsEnglish));
        _localizationService.SetLanguage(lang);
    }

    public event EventHandler<string>? ThemeChanged;

    [RelayCommand]
    private void SetTheme(string theme)
    {
        SelectedTheme = theme;
        OnPropertyChanged(nameof(IsLightTheme));
        OnPropertyChanged(nameof(IsDarkTheme));
        OnPropertyChanged(nameof(IsSystemTheme));
        ThemeChanged?.Invoke(this, theme);
        // Phase 9: IPreferencesService.Set("theme", theme)
    }

    public event EventHandler? SignedOut;

    [RelayCommand]
    private async Task SignOutAsync()
    {
        await RunSafeAsync(async () =>
        {
            await _authService.SignOutAsync();
            SignedOut?.Invoke(this, EventArgs.Empty);
        }, "Signing out...");
    }

    public override async Task InitializeAsync(object? parameter = null)
    {
        await RunSafeAsync(async () =>
        {
            CurrentUser = await _authService.GetCurrentUserAsync();
            // Phase 9: load from IPreferencesService
            // SelectedLanguage = await _prefsService.GetAsync("language", "en");
            // NotificationsEnabled = await _prefsService.GetAsync("notifications_enabled", true);
        }, "Loading...");
    }

    partial void OnNotificationsEnabledChanged(bool value)
    {
        // Phase 9: IPreferencesService.Set("notifications_enabled", value);
    }
}
