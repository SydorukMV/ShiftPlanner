using Riok.Mapperly.Abstractions;
using ShiftPlanner.Api.Contracts;
using ShiftPlanner.Data.Entities;

namespace ShiftPlanner.Api.Mapping;

[Mapper]
public partial class ShiftPlannerMapper
{
    [MapProperty(nameof(Employee.Role) + "." + nameof(Role.Name), nameof(EmployeeDto.RoleName))]
    [MapperIgnoreSource(nameof(Employee.Qualifications))]
    [MapperIgnoreSource(nameof(Employee.Assignments))]
    [MapperIgnoreSource(nameof(Employee.Unavailabilities))]
    public partial EmployeeDto ToDto(Employee entity);

    public partial IQueryable<EmployeeDto> ProjectToDto(IQueryable<Employee> query);

    [MapperIgnoreTarget(nameof(Employee.Id))]
    [MapperIgnoreTarget(nameof(Employee.Role))]
    [MapperIgnoreTarget(nameof(Employee.IsActive))]
    [MapperIgnoreTarget(nameof(Employee.Qualifications))]
    [MapperIgnoreTarget(nameof(Employee.Assignments))]
    [MapperIgnoreTarget(nameof(Employee.Unavailabilities))]
    public partial Employee ToEntity(CreateEmployeeDto dto);

    [MapperIgnoreTarget(nameof(Employee.Id))]
    [MapperIgnoreTarget(nameof(Employee.PersonnelNumber))]
    [MapperIgnoreTarget(nameof(Employee.Role))]
    [MapperIgnoreTarget(nameof(Employee.Qualifications))]
    [MapperIgnoreTarget(nameof(Employee.Assignments))]
    [MapperIgnoreTarget(nameof(Employee.Unavailabilities))]
    public partial void Update(UpdateEmployeeDto dto, Employee target);

    [MapProperty(nameof(Unavailability.Employee) + "." + nameof(Employee.FullName), nameof(UnavailabilityDto.EmployeeName))]
    public partial UnavailabilityDto ToDto(Unavailability entity);

    public partial IQueryable<UnavailabilityDto> ProjectToDto(IQueryable<Unavailability> query);

    [MapProperty(nameof(SwapRequest.Shift) + "." + nameof(Shift.StartsAt), nameof(SwapRequestDto.ShiftStartsAt))]
    [MapProperty(nameof(SwapRequest.FromEmployee) + "." + nameof(Employee.FullName), nameof(SwapRequestDto.FromEmployeeName))]
    [MapProperty(nameof(SwapRequest.ToEmployee) + "." + nameof(Employee.FullName), nameof(SwapRequestDto.ToEmployeeName))]
    [MapperIgnoreSource(nameof(SwapRequest.CounterShift))]
    public partial SwapRequestDto ToDto(SwapRequest entity);

    public partial IQueryable<SwapRequestDto> ProjectToDto(IQueryable<SwapRequest> query);

    [MapperIgnoreSource(nameof(WorkZone.Shifts))]
    public partial WorkZoneDto ToDto(WorkZone entity);

    [MapperIgnoreSource(nameof(ShiftType.Shifts))]
    public partial ShiftTypeDto ToDto(ShiftType entity);

    [MapperIgnoreSource(nameof(Role.Employees))]
    public partial RoleDto ToDto(Role entity);
}
