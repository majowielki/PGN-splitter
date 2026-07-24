using Microsoft.AspNetCore.Mvc;
using PgnSplitter.Models.Dto;

namespace PgnSplitter.Controllers;

/// <summary>
/// Prosty health-check. Służy też jako pionowy przekrój potwierdzający, że frontend
/// dogaduje się z backendem przez proxy dev.
/// </summary>
[ApiController]
[Route("api/v1/health")]
[Produces("application/json")]
public sealed class HealthController : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<HealthStatusDTO>), StatusCodes.Status200OK)]
    public ActionResult<ApiResponse<HealthStatusDTO>> Get()
    {
        var status = new HealthStatusDTO(Status: "ok", Timestamp: DateTimeOffset.UtcNow);
        return Ok(ApiResponse<HealthStatusDTO>.Success(status));
    }
}

/// <summary>Minimalny status zdrowia usługi.</summary>
public sealed record HealthStatusDTO(string Status, DateTimeOffset Timestamp);
