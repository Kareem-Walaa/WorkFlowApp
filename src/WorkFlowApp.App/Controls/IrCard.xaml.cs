using WorkFlowApp.Core.Models;

namespace WorkFlowApp.App.Controls;

public partial class IrCard : ContentView
{
    public static readonly BindableProperty RequestProperty =
        BindableProperty.Create(nameof(Request), typeof(InspectionRequest), typeof(IrCard));

    public static readonly BindableProperty TapCommandProperty =
        BindableProperty.Create(nameof(TapCommand), typeof(System.Windows.Input.ICommand), typeof(IrCard));

    public InspectionRequest? Request
    {
        get => (InspectionRequest?)GetValue(RequestProperty);
        set => SetValue(RequestProperty, value);
    }

    public System.Windows.Input.ICommand? TapCommand
    {
        get => (System.Windows.Input.ICommand?)GetValue(TapCommandProperty);
        set => SetValue(TapCommandProperty, value);
    }

    public IrCard()
    {
        InitializeComponent();
    }
}
