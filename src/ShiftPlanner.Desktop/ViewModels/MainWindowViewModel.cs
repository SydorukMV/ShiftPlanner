using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ShiftPlanner.Desktop.ViewModels;

public partial class MainWindowViewModel(EmployeesViewModel employees, ShiftsViewModel shifts) : ViewModelBase
{
    public EmployeesViewModel Employees { get; } = employees;

    public ShiftsViewModel Shifts { get; } = shifts;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmployeesPage), nameof(IsShiftsPage))]
    public partial ViewModelBase? CurrentPage { get; set; }

    public bool IsEmployeesPage => CurrentPage == Employees;

    public bool IsShiftsPage => CurrentPage == Shifts;

    [RelayCommand]
    private async Task ShowEmployeesAsync()
    {
        CurrentPage = Employees;
        if (!Employees.IsLoaded)
        {
            await Employees.LoadCommand.ExecuteAsync(null);
        }
    }

    [RelayCommand]
    private async Task ShowShiftsAsync()
    {
        CurrentPage = Shifts;
        if (!Shifts.IsLoaded)
        {
            await Shifts.LoadCommand.ExecuteAsync(null);
        }
    }
}
