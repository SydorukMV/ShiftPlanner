using CommunityToolkit.Mvvm.ComponentModel;
using ShiftPlanner.Desktop.Services;

namespace ShiftPlanner.Desktop.ViewModels;

public partial class EmployeeItemViewModel : ObservableObject
{
    public EmployeeItemViewModel(EmployeeDto dto)
    {
        Id = dto.Id;
        Update(dto);
    }

    public int Id { get; }

    public EmployeeDto Dto { get; private set; } = null!;

    [ObservableProperty]
    public partial string PersonnelNumber { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string FullName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Email { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string RoleName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial decimal HourlyRate { get; set; }

    [ObservableProperty]
    public partial int MaxWeeklyHours { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText))]
    public partial bool IsActive { get; set; }

    public string StatusText => IsActive ? "Активний" : "Неактивний";

    public void Update(EmployeeDto dto)
    {
        Dto = dto;
        PersonnelNumber = dto.PersonnelNumber;
        FullName = dto.FullName;
        Email = dto.Email;
        RoleName = dto.RoleName;
        HourlyRate = dto.HourlyRate;
        MaxWeeklyHours = dto.MaxWeeklyHours;
        IsActive = dto.IsActive;
    }
}
