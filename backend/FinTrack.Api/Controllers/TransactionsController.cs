using FinTrack.Api.Common;
using FinTrack.Api.DTOs;
using FinTrack.Api.Models;
using FinTrack.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinTrack.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/transactions")]
public class TransactionsController : ControllerBase
{
    private readonly TransactionService _service;

    public TransactionsController(TransactionService service) => _service = service;

    /// <summary>Lista movimientos con filtros opcionales: month=yyyy-MM, categoryId, type=Income|Expense.</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResponse<TransactionResponse>>> List(
        [FromQuery] string? month, [FromQuery] int? categoryId, [FromQuery] CategoryType? type,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        Ok(await _service.ListAsync(User.GetUserId(), month, categoryId, type, page, pageSize));

    [HttpPost]
    public async Task<ActionResult<TransactionResponse>> Create(TransactionRequest request)
    {
        var created = await _service.CreateAsync(User.GetUserId(), request);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<TransactionResponse>> Update(int id, TransactionRequest request) =>
        Ok(await _service.UpdateAsync(User.GetUserId(), id, request));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await _service.DeleteAsync(User.GetUserId(), id);
        return NoContent();
    }
}
