using Avalonia.Controls;
using ShiftPlanner.Desktop.ViewModels;

namespace ShiftPlanner.Desktop.Views;

public partial class ConfirmWindow : Window
{
    public ConfirmWindow()
    {
        InitializeComponent();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (DataContext is ConfirmViewModel viewModel)
        {
            viewModel.CloseRequested += result => Close(result);
        }
    }
}
