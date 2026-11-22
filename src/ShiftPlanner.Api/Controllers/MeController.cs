using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShiftPlanner.Api.Authorization;
using ShiftPlanner.Api.Contracts;
using ShiftPlanner.Api.Services;
using ShiftPlanner.Data;

namespace ShiftPlanner.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/me")]
[Produces("application/json")]
[Authorize(Policy = Policies.EmployeeAccess)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
public sealed class MeController(IShiftService shifts, ICurrentUser currentUser, TimeProvider clock) : ControllerBase
{
    /// <summary>Повертає власний графік працівника.</summary>
    /// <param name="from">Початок періоду; за замовчуванням понеділок поточного тижня.</param>
    /// <param name="to">Кінець періоду; за замовчуванням через 14 днів від початку.</param>
    /// <response code="200">Графік сформовано.</response>
    /// <response code="400">Кінець періоду раніше за початок.</response>
    /// <response code="403">Обліковий запис не пов'язаний із працівником.</response>
    [HttpGet("schedule")]
    [ProducesResponseType<IReadOnlyList<ScheduleItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<ScheduleItemDto>>> GetSchedule(DateTime? from, DateTime? to, CancellationToken ct)
    {
        var start = from ?? SchedulingRules.WeekStart(clock.GetLocalNow().DateTime);
        var end = to ?? start.AddDays(14);
        if (end <= start)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Некоректний період", detail: "Кінець періоду має бути пізніше за початок.");
        }

        var employeeId = await currentUser.GetEmployeeIdAsync(ct);
        return Ok(await shifts.GetScheduleAsync(employeeId, start, end, ct));
    }
}
