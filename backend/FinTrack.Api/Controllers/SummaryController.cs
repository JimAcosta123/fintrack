using System.Globalization;
using FinTrack.Api.Common;
using FinTrack.Api.DTOs;
using FinTrack.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinTrack.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/summary")]
public class SummaryController : ControllerBase
{
    private readonly SummaryService _service;
    private readonly TimeProvider _clock;

    public SummaryController(SummaryService service, TimeProvider clock)
    {
        _service = service;
        _clock = clock;
    }

    /// <summary>Resumen del mes (yyyy-MM; por defecto el actual): totales, balance, gasto por categoria y tendencia de 6 meses.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(SummaryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<SummaryResponse>> Get([FromQuery] string? month, CancellationToken ct)
    {
        month ??= _clock.GetLocalNow().ToString("yyyy-MM", CultureInfo.InvariantCulture);
        return Ok(await _service.GetAsync(User.GetUserId(), month, ct));
    }
}
