using Asp.Versioning;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShiftPlanner.Api.Authorization;
using ShiftPlanner.Api.Contracts;
using ShiftPlanner.Api.Services;

namespace ShiftPlanner.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/shifts")]
[Produces("application/json")]
[Authorize]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
public sealed class ShiftsController(IShiftService service) : ControllerBase
{
    /// <summary>Повертає сторінку змін графіка.</summary>
    /// <param name="query">Фільтри за зоною, періодом, статусом і нестачею працівників, сортування та пагінація.</param>
    /// <response code="200">Сторінку змін сформовано.</response>
    /// <response code="400">Некоректні параметри запиту.</response>
    [HttpGet]
    [ProducesResponseType<PagedResponse<ShiftDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResponse<ShiftDto>>> GetShifts([FromQuery] ShiftQuery query, CancellationToken ct)
        => Ok(await service.GetAsync(query, ct));

    /// <summary>Повертає зміну разом із призначеними працівниками.</summary>
    /// <param name="id">Ідентифікатор зміни.</param>
    /// <response code="200">Зміну знайдено.</response>
    /// <response code="404">Зміну не знайдено.</response>
    [HttpGet("{id:int}", Name = nameof(GetShift))]
    [ProducesResponseType<ShiftDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ShiftDetailsDto>> GetShift(int id, CancellationToken ct)
    {
        var shift = await service.GetByIdAsync(id, ct);
        return shift is null
            ? Problem(statusCode: StatusCodes.Status404NotFound, title: "Ресурс не знайдено", detail: $"Зміна з Id={id} відсутня.")
            : Ok(shift);
    }

    /// <summary>Створює зміну в графіку.</summary>
    /// <param name="dto">Зона, тип, час початку, потрібна кількість працівників і статус.</param>
    /// <response code="201">Зміну створено.</response>
    /// <response code="400">Помилка валідації.</response>
    /// <response code="403">Недостатньо прав.</response>
    /// <response code="409">У зоні вже є зміна з таким часом початку.</response>
    /// <response code="422">Зона або тип зміни не існує.</response>
    [HttpPost]
    [Authorize(Policy = Policies.ManageSchedule)]
    [Consumes("application/json")]
    [ProducesResponseType<ShiftDetailsDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ShiftDetailsDto>> Create(CreateShiftDto dto, [FromServices] IValidator<CreateShiftDto> validator, CancellationToken ct)
    {
        var result = await validator.ValidateAsync(dto, ct);
        if (!result.IsValid)
        {
            return ValidationProblem(new ValidationProblemDetails(result.ToDictionary()));
        }

        var created = await service.CreateAsync(dto, ct);
        var version = HttpContext.RequestedApiVersion?.ToString();
        return CreatedAtRoute(nameof(GetShift), new { id = created.Id, version }, created);
    }

    /// <summary>Повністю оновлює зміну з перевіркою версії запису.</summary>
    /// <param name="id">Ідентифікатор зміни.</param>
    /// <param name="dto">Нові дані зміни та Version, отримана під час читання.</param>
    /// <response code="204">Зміну оновлено.</response>
    /// <response code="400">Помилка валідації.</response>
    /// <response code="403">Недостатньо прав.</response>
    /// <response code="404">Зміну не знайдено.</response>
    /// <response code="409">Зміну вже змінив інший користувач або слот зайнятий.</response>
    /// <response code="422">Порушено бізнес-правило.</response>
    [HttpPut("{id:int}")]
    [Authorize(Policy = Policies.ManageSchedule)]
    [Consumes("application/json")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Update(int id, UpdateShiftDto dto, [FromServices] IValidator<UpdateShiftDto> validator, CancellationToken ct)
    {
        var result = await validator.ValidateAsync(dto, ct);
        if (!result.IsValid)
        {
            return ValidationProblem(new ValidationProblemDetails(result.ToDictionary()));
        }

        return await service.UpdateAsync(id, dto, ct) ? NoContent() : NotFound();
    }

    /// <summary>Видаляє зміну разом із призначеннями.</summary>
    /// <param name="id">Ідентифікатор зміни.</param>
    /// <response code="204">Зміну видалено.</response>
    /// <response code="403">Недостатньо прав.</response>
    /// <response code="404">Зміну не знайдено.</response>
    /// <response code="409">Зміна використовується в запиті на обмін.</response>
    [HttpDelete("{id:int}")]
    [Authorize(Policy = Policies.ManageSchedule)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
        => await service.DeleteAsync(id, ct) ? NoContent() : NotFound();

    /// <summary>Призначає працівника на зміну з перевіркою правил планування.</summary>
    /// <param name="id">Ідентифікатор зміни.</param>
    /// <param name="dto">Ідентифікатор працівника.</param>
    /// <response code="201">Працівника призначено.</response>
    /// <response code="400">Помилка валідації.</response>
    /// <response code="403">Недостатньо прав.</response>
    /// <response code="404">Зміну не знайдено.</response>
    /// <response code="409">Працівник уже призначений на зміну.</response>
    /// <response code="422">Конфлікт графіка, недостатній відпочинок, недоступність, перевищення годин або зміна укомплектована.</response>
    [HttpPost("{id:int}/assignments")]
    [Authorize(Policy = Policies.ManageSchedule)]
    [Consumes("application/json")]
    [ProducesResponseType<AssignedEmployeeDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<AssignedEmployeeDto>> Assign(int id, AssignEmployeeDto dto, CancellationToken ct)
    {
        var assignment = await service.AssignAsync(id, dto.EmployeeId, ct);
        var version = HttpContext.RequestedApiVersion?.ToString();
        return CreatedAtRoute(nameof(GetShift), new { id, version }, assignment);
    }

    /// <summary>Знімає працівника зі зміни.</summary>
    /// <param name="id">Ідентифікатор зміни.</param>
    /// <param name="employeeId">Ідентифікатор працівника.</param>
    /// <response code="204">Призначення видалено.</response>
    /// <response code="403">Недостатньо прав.</response>
    /// <response code="404">Призначення не знайдено.</response>
    [HttpDelete("{id:int}/assignments/{employeeId:int}")]
    [Authorize(Policy = Policies.ManageSchedule)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Unassign(int id, int employeeId, CancellationToken ct)
        => await service.UnassignAsync(id, employeeId, ct) ? NoContent() : NotFound();
}
