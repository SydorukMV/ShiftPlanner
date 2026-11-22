using ShiftPlanner.Desktop.Services;
using ShiftPlanner.Desktop.ViewModels;

namespace ShiftPlanner.Desktop.Tests;

public sealed class FakeEmployeeService : IEmployeeService
{
    public List<EmployeeDto> Employees { get; } = [];

    public Exception? Error { get; set; }

    public List<int> Deleted { get; } = [];

    public List<SaveEmployeeRequest> Saved { get; } = [];

    public Task<IReadOnlyList<EmployeeDto>> GetEmployeesAsync(CancellationToken ct = default) =>
        Error is null
            ? Task.FromResult<IReadOnlyList<EmployeeDto>>(Employees.ToList())
            : Task.FromException<IReadOnlyList<EmployeeDto>>(Error);

    public Task<IReadOnlyList<RoleDto>> GetRolesAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<RoleDto>>([new RoleDto(1, "Касир"), new RoleDto(2, "Продавець-консультант")]);

    public Task<IReadOnlyList<UnavailabilityDto>> GetUnavailabilitiesAsync(int employeeId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<UnavailabilityDto>>([]);

    public Task<EmployeeDto> CreateAsync(SaveEmployeeRequest request, CancellationToken ct = default)
    {
        Saved.Add(request);
        var dto = new EmployeeDto(100, request.PersonnelNumber, request.FullName, request.Email, request.RoleId, "Касир",
            request.HourlyRate, request.MaxWeeklyHours, request.IsActive);
        return Task.FromResult(dto);
    }

    public Task<EmployeeDto> UpdateAsync(int id, SaveEmployeeRequest request, CancellationToken ct = default)
    {
        Saved.Add(request);
        return Task.FromResult(new EmployeeDto(id, request.PersonnelNumber, request.FullName, request.Email, request.RoleId, "Касир",
            request.HourlyRate, request.MaxWeeklyHours, request.IsActive));
    }

    public Task DeleteAsync(int id, CancellationToken ct = default)
    {
        Deleted.Add(id);
        return Task.CompletedTask;
    }

    public Task DeleteUnavailabilityAsync(int id, CancellationToken ct = default) => Task.CompletedTask;
}

public sealed class FakeDialogService : IDialogService
{
    public bool ConfirmResult { get; set; } = true;

    public int ConfirmCalls { get; private set; }

    public Func<EmployeeEditorViewModel, bool> Editor { get; set; } = _ => false;

    public Task<bool> ConfirmAsync(string title, string message)
    {
        ConfirmCalls++;
        return Task.FromResult(ConfirmResult);
    }

    public Task<bool> EditEmployeeAsync(EmployeeEditorViewModel editor) => Task.FromResult(Editor(editor));
}
