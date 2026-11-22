using Riok.Mapperly.Abstractions;
using ShiftPlanner.Desktop.Models;
using ShiftPlanner.Desktop.Services;

namespace ShiftPlanner.Desktop.Mapping;

[Mapper]
public partial class EmployeeMapper
{
    [MapProperty(nameof(EmployeeDto.MaxWeeklyHours), nameof(EmployeeEditModel.WeeklyHoursLimit))]
    [MapperIgnoreSource(nameof(EmployeeDto.Id))]
    [MapperIgnoreSource(nameof(EmployeeDto.RoleName))]
    public partial EmployeeEditModel ToEditModel(EmployeeDto source);

    [MapProperty(nameof(EmployeeEditModel.WeeklyHoursLimit), nameof(SaveEmployeeRequest.MaxWeeklyHours))]
    [MapperIgnoreSource(nameof(EmployeeEditModel.HasErrors))]
    public partial SaveEmployeeRequest ToRequest(EmployeeEditModel source);
}
