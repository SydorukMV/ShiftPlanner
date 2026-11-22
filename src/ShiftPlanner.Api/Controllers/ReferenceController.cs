using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShiftPlanner.Api.Contracts;
using ShiftPlanner.Api.Services;

namespace ShiftPlanner.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/reference")]
[Produces("application/json")]
[Authorize]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
public sealed class ReferenceController(IReferenceService service) : ControllerBase
{
    /// <summary>Повертає довідник робочих зон.</summary>
    /// <response code="200">Довідник сформовано.</response>
    [HttpGet("work-zones")]
    [ProducesResponseType<IReadOnlyList<WorkZoneDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<WorkZoneDto>>> GetWorkZones(CancellationToken ct)
        => Ok(await service.GetWorkZonesAsync(ct));

    /// <summary>Повертає довідник типів змін.</summary>
    /// <response code="200">Довідник сформовано.</response>
    [HttpGet("shift-types")]
    [ProducesResponseType<IReadOnlyList<ShiftTypeDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ShiftTypeDto>>> GetShiftTypes(CancellationToken ct)
        => Ok(await service.GetShiftTypesAsync(ct));

    /// <summary>Повертає довідник ролей працівників.</summary>
    /// <response code="200">Довідник сформовано.</response>
    [HttpGet("roles")]
    [ProducesResponseType<IReadOnlyList<RoleDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<RoleDto>>> GetRoles(CancellationToken ct)
        => Ok(await service.GetRolesAsync(ct));
}
