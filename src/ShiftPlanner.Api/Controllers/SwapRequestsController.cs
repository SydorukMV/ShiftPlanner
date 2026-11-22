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
[Route("api/v{version:apiVersion}/swap-requests")]
[Produces("application/json")]
[Authorize(Policy = Policies.EmployeeAccess)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
public sealed class SwapRequestsController(ISwapRequestService service, ICurrentUser currentUser) : ControllerBase
{
    /// <summary>Повертає запити на обмін або передачу змін.</summary>
    /// <param name="query">Статус, напрям сортування та пагінація.</param>
    /// <response code="200">Сторінку сформовано. Працівник бачить лише запити за своєю участю.</response>
    /// <response code="400">Некоректні параметри запиту.</response>
    [HttpGet]
    [ProducesResponseType<PagedResponse<SwapRequestDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResponse<SwapRequestDto>>> GetSwapRequests([FromQuery] SwapRequestQuery query, CancellationToken ct)
    {
        int? participant = currentUser.CanManageSchedule ? null : await currentUser.GetEmployeeIdAsync(ct);
        return Ok(await service.GetAsync(query, participant, ct));
    }

    /// <summary>Повертає запит за ідентифікатором.</summary>
    /// <param name="id">Ідентифікатор запиту.</param>
    /// <response code="200">Запит знайдено.</response>
    /// <response code="404">Запит не знайдено або він не стосується користувача.</response>
    [HttpGet("{id:int}", Name = nameof(GetSwapRequest))]
    [ProducesResponseType<SwapRequestDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SwapRequestDto>> GetSwapRequest(int id, CancellationToken ct)
    {
        var request = await service.GetByIdAsync(id, ct);
        if (request is not null && !currentUser.CanManageSchedule)
        {
            var employeeId = await currentUser.GetEmployeeIdAsync(ct);
            if (request.FromEmployeeId != employeeId && request.ToEmployeeId != employeeId)
            {
                request = null;
            }
        }

        return request is null
            ? Problem(statusCode: StatusCodes.Status404NotFound, title: "Ресурс не знайдено", detail: $"Запит з Id={id} відсутній.")
            : Ok(request);
    }

    /// <summary>Подає запит на передачу або обмін власної зміни.</summary>
    /// <param name="dto">Тип запиту, зміна, працівник-отримувач і зустрічна зміна для обміну.</param>
    /// <response code="201">Запит створено.</response>
    /// <response code="400">Помилка валідації.</response>
    /// <response code="409">Для зміни вже є запит, що очікує розгляду.</response>
    /// <response code="422">Користувач не призначений на зміну або отримувач некоректний.</response>
    [HttpPost]
    [Consumes("application/json")]
    [ProducesResponseType<SwapRequestDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<SwapRequestDto>> Create(CreateSwapRequestDto dto, [FromServices] IValidator<CreateSwapRequestDto> validator, CancellationToken ct)
    {
        var validation = await validator.ValidateAsync(dto, ct);
        if (!validation.IsValid)
        {
            return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));
        }

        var employeeId = await currentUser.GetEmployeeIdAsync(ct);
        var created = await service.CreateAsync(employeeId, dto, ct);
        var version = HttpContext.RequestedApiVersion?.ToString();
        return CreatedAtRoute(nameof(GetSwapRequest), new { id = created.Id, version }, created);
    }

    /// <summary>Погоджує запит і перепризначає зміни в одній транзакції.</summary>
    /// <param name="id">Ідентифікатор запиту.</param>
    /// <response code="200">Запит погоджено, графік оновлено.</response>
    /// <response code="403">Погоджувати запити може лише менеджер.</response>
    /// <response code="404">Запит не знайдено.</response>
    /// <response code="409">Запит уже розглянуто.</response>
    /// <response code="422">Перепризначення порушує правила планування.</response>
    [HttpPost("{id:int}/approve")]
    [Authorize(Policy = Policies.ManageSchedule)]
    [ProducesResponseType<SwapRequestDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<SwapRequestDto>> Approve(int id, CancellationToken ct)
        => Ok(await service.ApproveAsync(id, ct));
}
