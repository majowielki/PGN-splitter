using Microsoft.AspNetCore.Mvc;
using PgnSplitter.Interfaces;
using PgnSplitter.Models.Dto;

namespace PgnSplitter.Controllers;

/// <summary>
/// Endpoint rozbijający repertuary. Cienki: walidację wejścia egzekwuje <c>[ApiController]</c>
/// (automatyczne 400 sformatowane na <see cref="ApiResponse{T}"/>), a błędy domenowe łapie
/// globalny middleware. Kontroler tylko deleguje do serwisu i pakuje wynik.
/// </summary>
[ApiController]
[Route("api/v1/pgn")]
[Produces("application/json")]
public sealed class PgnController(IPgnSplitService splitService) : ControllerBase
{
    // ~25 MB — zapas ponad limit 20 MB treści (narzut JSON/base). Za duże żądanie → 413.
    private const long MaxRequestBytes = 25_000_000;

    private readonly IPgnSplitService _splitService = splitService ?? throw new ArgumentNullException(nameof(splitService));

    [HttpPost("split")]
    [RequestSizeLimit(MaxRequestBytes)]
    [ProducesResponseType(typeof(ApiResponse<SplitResultDTO>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status413PayloadTooLarge)]
    public ActionResult<ApiResponse<SplitResultDTO>> Split([FromBody] SplitRequestDTO request)
    {
        var result = _splitService.Split(request);
        return Ok(ApiResponse<SplitResultDTO>.Success(result));
    }
}
