using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WorkFlowApp.Core.Services.Localization;

namespace WorkFlowApp.Core.ViewModels.Base;

/// <summary>
/// Base ViewModel providing common properties shared by all screens:
/// busy state, title, error handling, and navigation.
/// </summary>
public abstract partial class BaseViewModel : ObservableObject
{
    // ─── Busy / Loading State ─────────────────────────────────────────────
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    private bool _isBusy;

    [ObservableProperty]
    private string _busyMessage = string.Empty;

    public bool IsNotBusy => !IsBusy;

    // ─── Page Title ───────────────────────────────────────────────────────
    [ObservableProperty]
    private string _title = string.Empty;

    /// <summary>
    /// Sets Title from a resx key and keeps it live-updated when the app
    /// language changes (no restart needed).
    /// </summary>
    protected void BindTitle(string resourceKey)
    {
        Title = LocalizationResourceManager.Instance[resourceKey];
        LocalizationResourceManager.Instance.PropertyChanged += (_, _) =>
        {
            Title = LocalizationResourceManager.Instance[resourceKey];
        };
    }

    // ─── Error State ──────────────────────────────────────────────────────
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string _errorMessage = string.Empty;

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

    // ─── Success State ────────────────────────────────────────────────────
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSuccessMessage))]
    private string _successMessage = string.Empty;

    public bool HasSuccessMessage => !string.IsNullOrEmpty(SuccessMessage);

    // ─── Helpers ──────────────────────────────────────────────────────────

    /// <summary>
    /// Runs an async operation with busy state management and error handling.
    /// </summary>
    protected async Task RunSafeAsync(Func<Task> operation, string busyMessage = "Loading...")
    {
        if (IsBusy) return;

        try
        {
            IsBusy = true;
            BusyMessage = busyMessage;
            ErrorMessage = string.Empty;
            await operation();
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
            BusyMessage = string.Empty;
        }
    }

    /// <summary>Clears all error and success messages.</summary>
    [RelayCommand]
    protected void ClearMessages()
    {
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
    }

    /// <summary>Called when the page navigates to this ViewModel.</summary>
    public virtual Task InitializeAsync(object? parameter = null) => Task.CompletedTask;
}
