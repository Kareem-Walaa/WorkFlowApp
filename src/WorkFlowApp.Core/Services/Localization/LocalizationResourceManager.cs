using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Resources;

namespace WorkFlowApp.Core.Services.Localization;

/// <summary>
/// Singleton wrapper around the generated resx ResourceManager that raises
/// <see cref="INotifyPropertyChanged"/> on culture change so XAML bindings
/// created via the App project's TranslateExtension refresh live, without an app restart.
/// </summary>
public sealed class LocalizationResourceManager : INotifyPropertyChanged
{
    public static LocalizationResourceManager Instance { get; } = new();

    private readonly ResourceManager _resourceManager;
    private CultureInfo _currentCulture;

    private LocalizationResourceManager()
    {
        _resourceManager = new ResourceManager(
            "WorkFlowApp.Core.Resources.Strings.AppResources",
            typeof(LocalizationResourceManager).GetTypeInfo().Assembly);
        _currentCulture = CultureInfo.CurrentUICulture;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string this[string key] => _resourceManager.GetString(key, _currentCulture) ?? key;

    public void SetCulture(CultureInfo culture)
    {
        _currentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
        CultureInfo.CurrentCulture = culture;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
    }

    public CultureInfo CurrentCulture => _currentCulture;
}
