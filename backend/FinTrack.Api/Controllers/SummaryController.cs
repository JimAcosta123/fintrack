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

    public SummaryController(SummaryService service) => _service = service;

    /// <summary>Resumen del mes (yyyy-MM): totales, balance, gasto por categoria y tendencia de 6 meses.</summary>
    [HttpGet]
    public async Task<ActionResult<SummaryResponse>> Get([FromQuery] string? month)
    {
        month ??= DateTime.Today.ToString("yyyy-MM");
        return Ok(await _service.GetAsync(User.GetUserId(), month));
    }
}
