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
[Route("api/v{version:apiVersion}/unavailabilities")]
[Produces("application/json")]
[Authorize(Policy = Policies.EmployeeAccess)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
public sealed class UnavailabilitiesController(
    IUnavailabilityService service,
    ICurrentUser currentUser,
    IAuthorizationService authorization) : ControllerBase
{
    /// <summary>Повертає періоди недоступності. Працівник бачить лише власні, менеджер – усі.</summary>
    /// <param name="query">Працівник, дата, напрям сортування та пагінація.</param>
    /// <response code="200">Сторінку сформовано.</response>
    /// <response code="400">Некоректні параметри запиту.</response>
    /// <response code="403">Спроба переглянути недоступність іншого працівника.</response>
    [HttpGet]
    [ProducesResponseType<PagedResponse<UnavailabilityDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResponse<UnavailabilityDto>>> GetUnavailabilities([FromQuery] UnavailabilityQuery query, CancellationToken ct)
    {
        if (query.EmployeeId is null && !currentUser.CanManageSchedule)
        {
            query.EmployeeId = await currentUser.GetEmployeeIdAsync(ct);
        }
        else if (query.EmployeeId is int employeeId)
        {
            var ownerEmail = await service.GetEmployeeEmailAsync(employeeId, ct);
            if (ownerEmail is null)
            {
                return Problem(statusCode: StatusCodes.Status404NotFound, title: "Ресурс не знайдено", detail: $"Працівник з Id={employeeId} відсутній.");
            }
            var result = await authorization.AuthorizeAsync(User, new EmployeeOwnedResource(ownerEmail), Policies.OwnerOrManager);
            if (!result.Succeeded)
            {
                return Forbid();
            }
        }

        return Ok(await service.GetAsync(query, ct));
    }

    /// <summary>Повертає період недоступності за ідентифікатором.</summary>
    /// <param name="id">Ідентифікатор періоду.</param>
    /// <response code="200">Період знайдено.</response>
    /// <response code="403">Період належить іншому працівнику.</response>
    /// <response code="404">Період не знайдено.</response>
    [HttpGet("{id:int}", Name = nameof(GetUnavailability))]
    [ProducesResponseType<UnavailabilityDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UnavailabilityDto>> GetUnavailability(int id, CancellationToken ct)
    {
        var ownerEmail = await service.GetOwnerEmailAsync(id, ct);
        if (ownerEmail is null)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Ресурс не знайдено", detail: $"Період недоступності з Id={id} відсутній.");
        }

        var result = await authorization.AuthorizeAsync(User, new EmployeeOwnedResource(ownerEmail), Policies.OwnerOrManager);
        return result.Succeeded ? Ok(await service.GetByIdAsync(id, ct)) : Forbid();
    }

    /// <summary>Додає період, коли працівник не може працювати.</summary>
    /// <param name="dto">Початок, кінець і причина; EmployeeId вказує лише менеджер.</param>
    /// <response code="201">Період створено.</response>
    /// <response code="400">Помилка валідації.</response>
    /// <response code="403">Працівник намагається додати період іншій особі.</response>
    /// <response code="409">Період перетинається з існуючим.</response>
    /// <response code="422">Працівника не існує.</response>
    [HttpPost]
    [Consumes("application/json")]
    [ProducesResponseType<UnavailabilityDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<UnavailabilityDto>> Create(CreateUnavailabilityDto dto, [FromServices] IValidator<CreateUnavailabilityDto> validator, CancellationToken ct)
    {
        var validation = await validator.ValidateAsync(dto, ct);
        if (!validation.IsValid)
        {
            return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));
        }

        int employeeId;
        if (dto.EmployeeId is int requested && currentUser.CanManageSchedule)
        {
            employeeId = requested;
        }
        else
        {
            employeeId = await currentUser.GetEmployeeIdAsync(ct);
            if (dto.EmployeeId is int other && other != employeeId)
            {
                return Forbid();
            }
        }

        var created = await service.CreateAsync(employeeId, dto, ct);
        var version = HttpContext.RequestedApiVersion?.ToString();
        return CreatedAtRoute(nameof(GetUnavailability), new { id = created.Id, version }, created);
    }

    /// <summary>Видаляє період недоступності. Дозволено власнику або менеджеру.</summary>
    /// <param name="id">Ідентифікатор періоду.</param>
    /// <response code="204">Період видалено.</response>
    /// <response code="403">Період належить іншому працівнику.</response>
    /// <response code="404">Період не знайдено.</response>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var ownerEmail = await service.GetOwnerEmailAsync(id, ct);
        if (ownerEmail is null)
        {
            return NotFound();
        }

        var result = await authorization.AuthorizeAsync(User, new EmployeeOwnedResource(ownerEmail), Policies.OwnerOrManager);
        if (!result.Succeeded)
        {
            return Forbid();
        }

        await service.DeleteAsync(id, ct);
        return NoContent();
    }
}
