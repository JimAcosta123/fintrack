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
[ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
public class TransactionsController : ControllerBase
{
    private readonly TransactionService _service;

    public TransactionsController(TransactionService service) => _service = service;

    /// <summary>Lista paginada. Filtros opcionales: month=yyyy-MM, categoryId, type=Income|Expense, search (en la descripcion).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<TransactionResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<TransactionResponse>>> List(
        [FromQuery] string? month, [FromQuery] int? categoryId, [FromQuery] CategoryType? type, [FromQuery] string? search,
        CancellationToken ct, [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        Ok(await _service.ListAsync(User.GetUserId(), new TransactionQuery(month, categoryId, type, search, page, pageSize), ct));

    /// <summary>Maximo de filas por exportacion (protege la memoria del servidor).</summary>
    public const int MaxExportRows = 50_000;

    /// <summary>
    /// Exporta TODOS los movimientos que cumplen los filtros (no solo una pagina) a CSV o Excel.
    /// format=csv|xlsx; acepta los mismos filtros que el listado: month, type, categoryId, search.
    /// </summary>
    [HttpGet("export")]
    [Produces("text/csv", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "application/json")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> Export(
        [FromQuery] string? format, [FromQuery] string? month, [FromQuery] int? categoryId, [FromQuery] CategoryType? type,
        [FromQuery] string? search, CancellationToken ct)
    {
        var kind = format?.Trim().ToUpperInvariant() switch
        {
            "CSV" => "csv",
            "XLSX" or "EXCEL" => "xlsx",
            _ => throw ApiException.BadRequest("El formato debe ser csv o xlsx"),
        };

        var rows = await _service.ListForExportAsync(
            User.GetUserId(), new TransactionQuery(month, categoryId, type, search), MaxExportRows, ct);

        // Datos financieros: que ningun proxy ni el navegador guarden copia
        Response.Headers.CacheControl = "no-store";
        var fileName = ExportFileName(month, type, kind);
        return kind == "csv"
            ? File(TransactionExporter.ToCsv(rows), "text/csv; charset=utf-8", fileName)
            : File(TransactionExporter.ToXlsx(rows), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
    }

    /// <summary>"fintrack-movimientos-2026-12-gastos.xlsx" (sin tildes, para cualquier sistema de archivos).</summary>
    public static string ExportFileName(string? month, CategoryType? type, string extension)
    {
        var parts = new List<string> { "fintrack-movimientos", string.IsNullOrWhiteSpace(month) ? "todos" : month.Trim() };
        if (type is not null) parts.Add(type == CategoryType.Income ? "ingresos" : "gastos");
        return $"{string.Join('-', parts)}.{extension}";
    }

    [HttpPost]
    [ProducesResponseType(typeof(TransactionResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<TransactionResponse>> Create(TransactionRequest request, CancellationToken ct)
    {
        var created = await _service.CreateAsync(User.GetUserId(), request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(TransactionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TransactionResponse>> Update(int id, TransactionRequest request, CancellationToken ct) =>
        Ok(await _service.UpdateAsync(User.GetUserId(), id, request, ct));

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _service.DeleteAsync(User.GetUserId(), id, ct);
        return NoContent();
    }
}
