using System.ComponentModel.DataAnnotations;

namespace ShiftPlanner.Api.Contracts;

public sealed record EmployeeDto(
    int Id, string PersonnelNumber, string FullName, string Email,
    int RoleId, string RoleName, decimal HourlyRate, int MaxWeeklyHours, bool IsActive);

public sealed record CreateEmployeeDto(
    [Required(ErrorMessage = "Табельний номер є обов'язковим.")]
    [RegularExpression(@"^E-\d{3}$", ErrorMessage = "Табельний номер має формат E-000.")]
    string PersonnelNumber,

    [Required(ErrorMessage = "ПІБ є обов'язковим.")]
    [StringLength(150, MinimumLength = 3, ErrorMessage = "ПІБ має містити від 3 до 150 символів.")]
    string FullName,

    [Required(ErrorMessage = "Email є обов'язковим.")]
    [EmailAddress(ErrorMessage = "Некоректний email.")]
    [StringLength(254)]
    string Email,

    [Range(1, int.MaxValue, ErrorMessage = "Роль є обов'язковою.")]
    int RoleId,

    [Range(typeof(decimal), "0", "10000", ErrorMessage = "Ставка має бути від 0 до 10000.")]
    decimal HourlyRate,

    [Range(1, 60, ErrorMessage = "Ліміт годин на тиждень має бути від 1 до 60.")]
    int MaxWeeklyHours);

public sealed record UpdateEmployeeDto(
    [Required(ErrorMessage = "ПІБ є обов'язковим.")]
    [StringLength(150, MinimumLength = 3, ErrorMessage = "ПІБ має містити від 3 до 150 символів.")]
    string FullName,

    [Required(ErrorMessage = "Email є обов'язковим.")]
    [EmailAddress(ErrorMessage = "Некоректний email.")]
    [StringLength(254)]
    string Email,

    [Range(1, int.MaxValue, ErrorMessage = "Роль є обов'язковою.")]
    int RoleId,

    [Range(typeof(decimal), "0", "10000", ErrorMessage = "Ставка має бути від 0 до 10000.")]
    decimal HourlyRate,

    [Range(1, 60, ErrorMessage = "Ліміт годин на тиждень має бути від 1 до 60.")]
    int MaxWeeklyHours,

    bool IsActive);

public sealed class EmployeeQuery : PageQuery
{
    [StringLength(100)]
    public string? Search { get; set; }

    public int? RoleId { get; set; }

    public bool? IsActive { get; set; }

    [RegularExpression("^(fullName|personnelNumber|hourlyRate)$", ErrorMessage = "Сортування можливе за fullName, personnelNumber або hourlyRate.")]
    public string SortBy { get; set; } = "fullName";
}
