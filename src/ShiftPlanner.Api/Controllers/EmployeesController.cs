using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShiftPlanner.Api.Authorization;
using ShiftPlanner.Api.Contracts;
using ShiftPlanner.Api.Services;

namespace ShiftPlanner.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/employees")]
[Produces("application/json")]
[Authorize(Policy = Policies.ManageSchedule)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
public sealed class EmployeesController(IEmployeeService service) : ControllerBase
{
    /// <summary>Повертає сторінку списку працівників.</summary>
    /// <param name="query">Пошук, фільтри за роллю й активністю, сортування та пагінація.</param>
    /// <response code="200">Сторінку списку сформовано.</response>
    /// <response code="400">Некоректні параметри запиту.</response>
    [HttpGet]
    [ProducesResponseType<PagedResponse<EmployeeDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResponse<EmployeeDto>>> GetEmployees([FromQuery] EmployeeQuery query, CancellationToken ct)
        => Ok(await service.GetAsync(query, ct));

    /// <summary>Повертає працівника за ідентифікатором.</summary>
    /// <param name="id">Ідентифікатор працівника.</param>
    /// <response code="200">Працівника знайдено.</response>
    /// <response code="404">Працівника не знайдено.</response>
    [HttpGet("{id:int}", Name = nameof(GetEmployee))]
    [ProducesResponseType<EmployeeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EmployeeDto>> GetEmployee(int id, CancellationToken ct)
    {
        var employee = await service.GetByIdAsync(id, ct);
        return employee is null
            ? Problem(statusCode: StatusCodes.Status404NotFound, title: "Ресурс не знайдено", detail: $"Працівник з Id={id} відсутній.")
            : Ok(employee);
    }

    /// <summary>Створює працівника.</summary>
    /// <param name="dto">Дані нового працівника.</param>
    /// <response code="201">Працівника створено.</response>
    /// <response code="400">Помилка валідації.</response>
    /// <response code="409">Табельний номер або email уже використовується.</response>
    /// <response code="422">Указана роль не існує.</response>
    [HttpPost]
    [Authorize(Policy = Policies.ManageStaff)]
    [Consumes("application/json")]
    [ProducesResponseType<EmployeeDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<EmployeeDto>> Create(CreateEmployeeDto dto, CancellationToken ct)
    {
        var created = await service.CreateAsync(dto, ct);
        var version = HttpContext.RequestedApiVersion?.ToString();
        return CreatedAtRoute(nameof(GetEmployee), new { id = created.Id, version }, created);
    }

    /// <summary>Повністю оновлює дані працівника.</summary>
    /// <param name="id">Ідентифікатор працівника.</param>
    /// <param name="dto">Нові дані працівника.</param>
    /// <response code="204">Дані оновлено.</response>
    /// <response code="400">Помилка валідації.</response>
    /// <response code="404">Працівника не знайдено.</response>
    /// <response code="409">Email уже використовується.</response>
    /// <response code="422">Указана роль не існує.</response>
    [HttpPut("{id:int}")]
    [Authorize(Policy = Policies.ManageStaff)]
    [Consumes("application/json")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Update(int id, UpdateEmployeeDto dto, CancellationToken ct)
        => await service.UpdateAsync(id, dto, ct) ? NoContent() : NotFound();

    /// <summary>Видаляє працівника без призначень на зміни.</summary>
    /// <param name="id">Ідентифікатор працівника.</param>
    /// <response code="204">Працівника видалено.</response>
    /// <response code="404">Працівника не знайдено.</response>
    /// <response code="409">Працівник має призначення на зміни.</response>
    [HttpDelete("{id:int}")]
    [Authorize(Policy = Policies.ManageStaff)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
        => await service.DeleteAsync(id, ct) ? NoContent() : NotFound();
}
