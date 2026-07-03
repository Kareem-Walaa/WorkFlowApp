using WorkFlowApp.Core.Models.Enums;
using WorkFlowApp.Core.Helpers;

namespace WorkFlowApp.App.Controls;

public partial class StatusBadge : ContentView
{
    public static readonly BindableProperty StatusProperty =
        BindableProperty.Create(nameof(Status), typeof(IrStatus), typeof(StatusBadge),
            defaultValue: IrStatus.Draft,
            propertyChanged: OnStatusChanged);

    public IrStatus Status
    {
        get => (IrStatus)GetValue(StatusProperty);
        set => SetValue(StatusProperty, value);
    }

    public Color BadgeColor   => Color.FromArgb(IrStatusHelper.GetBadgeColor(Status));
    public string BadgeText   => IrStatusHelper.GetLabel(Status).ToUpperInvariant();

    public StatusBadge()
    {
        InitializeComponent();
    }

    private static void OnStatusChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var badge = (StatusBadge)bindable;
        badge.OnPropertyChanged(nameof(BadgeColor));
        badge.OnPropertyChanged(nameof(BadgeText));
    }
}
