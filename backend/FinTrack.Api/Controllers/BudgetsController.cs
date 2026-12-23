using FinTrack.Api.Common;
using FinTrack.Api.DTOs;
using FinTrack.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinTrack.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/budgets")]
[ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
public class BudgetsController : ControllerBase
{
    private readonly BudgetService _service;

    public BudgetsController(BudgetService service) => _service = service;

    /// <summary>Presupuestos del usuario con lo gastado en el mes (yyyy-MM; por defecto el actual) y su estado: Ok, Warning (desde 80%) o Exceeded.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(BudgetOverviewResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<BudgetOverviewResponse>> Get([FromQuery] string? month, CancellationToken ct) =>
        Ok(await _service.GetOverviewAsync(User.GetUserId(), month ?? _service.CurrentMonth(), ct));

    /// <summary>Crea o actualiza el limite mensual de una categoria de gasto.</summary>
    [HttpPut("{categoryId:int}")]
    [ProducesResponseType(typeof(BudgetResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BudgetResponse>> Set(int categoryId, BudgetRequest request, CancellationToken ct) =>
        Ok(await _service.SetAsync(User.GetUserId(), categoryId, request, ct));

    /// <summary>Quita el presupuesto de una categoria.</summary>
    [HttpDelete("{categoryId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int categoryId, CancellationToken ct)
    {
        await _service.DeleteAsync(User.GetUserId(), categoryId, ct);
        return NoContent();
    }
}
