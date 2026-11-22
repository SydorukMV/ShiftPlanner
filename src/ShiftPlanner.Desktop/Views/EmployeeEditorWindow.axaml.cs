using Avalonia.Controls;
using ShiftPlanner.Desktop.ViewModels;

namespace ShiftPlanner.Desktop.Views;

public partial class EmployeeEditorWindow : Window
{
    public EmployeeEditorWindow()
    {
        InitializeComponent();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (DataContext is EmployeeEditorViewModel viewModel)
        {
            viewModel.CloseRequested += result => Close(result);
        }
    }
}
