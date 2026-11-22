using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;

namespace ShiftPlanner.Desktop.Controls;

public partial class StatusBanner : UserControl
{
    public static readonly StyledProperty<string?> MessageProperty =
        AvaloniaProperty.Register<StatusBanner, string?>(nameof(Message));

    public static readonly StyledProperty<ICommand?> DismissCommandProperty =
        AvaloniaProperty.Register<StatusBanner, ICommand?>(nameof(DismissCommand));

    public StatusBanner()
    {
        InitializeComponent();
    }

    public string? Message
    {
        get => GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }

    public ICommand? DismissCommand
    {
        get => GetValue(DismissCommandProperty);
        set => SetValue(DismissCommandProperty, value);
    }
}
