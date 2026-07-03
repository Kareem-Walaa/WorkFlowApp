namespace WorkFlowApp.Core.Services.Interfaces;

/// <summary>
/// Runtime UI language switching (Arabic RTL / English LTR). Persists the
/// chosen language and applies it immediately without an app restart.
/// </summary>
public interface ILocalizationService
{
    string CurrentLanguage { get; }
    bool IsRightToLeft { get; }
    void SetLanguage(string languageCode);
    void RestorePersistedLanguage();
    event EventHandler<string>? LanguageChanged;
}
