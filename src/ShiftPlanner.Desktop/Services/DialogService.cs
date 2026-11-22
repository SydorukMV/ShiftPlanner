using Avalonia.Controls;
using ShiftPlanner.Desktop.ViewModels;
using ShiftPlanner.Desktop.Views;

namespace ShiftPlanner.Desktop.Services;

public sealed class DialogService(Func<Window> owner) : IDialogService
{
    public Task<bool> ConfirmAsync(string title, string message) =>
        new ConfirmWindow { DataContext = new ConfirmViewModel(title, message) }.ShowDialog<bool>(owner());

    public Task<bool> EditEmployeeAsync(EmployeeEditorViewModel editor) =>
        new EmployeeEditorWindow { DataContext = editor }.ShowDialog<bool>(owner());
}
