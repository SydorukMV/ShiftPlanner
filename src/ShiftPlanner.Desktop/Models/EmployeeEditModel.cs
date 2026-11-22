using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ShiftPlanner.Desktop.Models;

public partial class EmployeeEditModel : ObservableValidator
{
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Вкажіть табельний номер.")]
    [RegularExpression(@"^E-\d{3}$", ErrorMessage = "Табельний номер має формат E-000.")]
    public partial string PersonnelNumber { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Вкажіть ПІБ.")]
    [StringLength(150, MinimumLength = 3, ErrorMessage = "ПІБ має містити від 3 до 150 символів.")]
    public partial string FullName { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Вкажіть email.")]
    [EmailAddress(ErrorMessage = "Некоректний email.")]
    public partial string Email { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Range(1, int.MaxValue, ErrorMessage = "Оберіть роль.")]
    public partial int RoleId { get; set; }

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Range(typeof(decimal), "1", "10000", ErrorMessage = "Ставка має бути від 1 до 10000 грн/год.")]
    public partial decimal HourlyRate { get; set; }

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Range(1, 60, ErrorMessage = "Ліміт має бути від 1 до 60 год на тиждень.")]
    public partial int WeeklyHoursLimit { get; set; } = 40;

    [ObservableProperty]
    public partial bool IsActive { get; set; } = true;

    public void ValidateAll() => ValidateAllProperties();
}
