using ShiftPlanner.Desktop.ViewModels;

namespace ShiftPlanner.Desktop.Services;

public interface IDialogService
{
    Task<bool> ConfirmAsync(string title, string message);
    Task<bool> EditEmployeeAsync(EmployeeEditorViewModel editor);
}
