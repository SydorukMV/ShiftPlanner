using CommunityToolkit.Mvvm.Input;

namespace ShiftPlanner.Desktop.ViewModels;

public partial class ConfirmViewModel(string title, string message) : ViewModelBase
{
    public event Action<bool>? CloseRequested;

    public string Title { get; } = title;

    public string Message { get; } = message;

    [RelayCommand]
    private void Confirm() => CloseRequested?.Invoke(true);

    [RelayCommand]
    private void Cancel() => CloseRequested?.Invoke(false);
}
