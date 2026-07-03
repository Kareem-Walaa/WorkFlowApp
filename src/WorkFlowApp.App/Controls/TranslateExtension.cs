using Microsoft.Maui.Controls.Xaml;
using WorkFlowApp.Core.Services.Localization;

namespace WorkFlowApp.App.Controls;

/// <summary>
/// XAML markup extension: {translate:Translate SomeKey} binds to
/// LocalizationResourceManager.Instance[SomeKey] and updates live when the
/// app language changes, without restarting the app.
/// </summary>
[ContentProperty(nameof(Key))]
[AcceptEmptyServiceProvider]
public sealed class TranslateExtension : IMarkupExtension<BindingBase>
{
    public string Key { get; set; } = string.Empty;

    public BindingBase ProvideValue(IServiceProvider serviceProvider)
    {
        return new Binding
        {
            Mode = BindingMode.OneWay,
            Path = $"[{Key}]",
            Source = LocalizationResourceManager.Instance,
        };
    }

    object IMarkupExtension.ProvideValue(IServiceProvider serviceProvider) => ProvideValue(serviceProvider);
}
