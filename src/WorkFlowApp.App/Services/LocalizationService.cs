using System.Globalization;
using WorkFlowApp.Core.Constants;
using WorkFlowApp.Core.Services.Interfaces;
using WorkFlowApp.Core.Services.Localization;

namespace WorkFlowApp.App.Services;

public class LocalizationService : ILocalizationService
{
    public string CurrentLanguage { get; private set; } = AppConstants.LangEnglish;
    public bool IsRightToLeft => CurrentLanguage == AppConstants.LangArabic;

    public event EventHandler<string>? LanguageChanged;

    public void SetLanguage(string languageCode)
    {
        CurrentLanguage = languageCode;
        var culture = new CultureInfo(languageCode == AppConstants.LangArabic ? "ar" : "en-US");

        LocalizationResourceManager.Instance.SetCulture(culture);

        Preferences.Default.Set(AppConstants.PrefLanguage, languageCode);

        ApplyFlowDirection();
        LanguageChanged?.Invoke(this, languageCode);
    }

    public void RestorePersistedLanguage()
    {
        var saved = Preferences.Default.Get(AppConstants.PrefLanguage, AppConstants.LangEnglish);
        SetLanguage(saved);
    }

    private void ApplyFlowDirection()
    {
        var flowDirection = IsRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        if (Application.Current?.Windows.Count > 0)
        {
            foreach (var window in Application.Current.Windows)
            {
                if (window.Page is not null)
                {
                    window.Page.FlowDirection = flowDirection;
                }
            }
        }
    }
}
