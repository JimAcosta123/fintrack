using System.Globalization;
using FinTrack.Api.Common;
using FinTrack.Api.Data;
using FinTrack.Api.DTOs;
using FinTrack.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FinTrack.Api.Services;

/// <summary>Filtros del listado de movimientos (todos opcionales).</summary>
public record TransactionQuery(
    string? Month = null, int? CategoryId = null, CategoryType? Type = null, string? Search = null,
    int Page = 1, int PageSize = 20);

public class TransactionService
{
    public const int MaxPageSize = 100;

    private readonly AppDbContext _db;

    public TransactionService(AppDbContext db) => _db = db;

    public async Task<PagedResponse<TransactionResponse>> ListAsync(int userId, TransactionQuery q, CancellationToken ct = default)
    {
        var page = Math.Max(q.Page, 1);
        var pageSize = Math.Clamp(q.PageSize, 1, MaxPageSize);

        var query = Filtered(userId, q);
        var total = await query.CountAsync(ct);
        // Proyeccion directa en SQL: solo se leen las columnas necesarias
        var items = await query.OrderByDescending(t => t.Date).ThenByDescending(t => t.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(t => new TransactionResponse(t.Id, t.Amount, t.Date, t.Description, t.CategoryId, t.Category!.Name, t.Category.Type))
            .ToListAsync(ct);

        return new PagedResponse<TransactionResponse>(items, page, pageSize, total, (int)Math.Ceiling(total / (double)pageSize));
    }

    /// <summary>
    /// Todos los movimientos que cumplen los filtros (sin paginar), del mas antiguo al mas reciente, para exportar.
    /// Lanza 400 si superan <paramref name="maxRows"/>, para no generar archivos gigantes en memoria.
    /// </summary>
    public async Task<List<TransactionResponse>> ListForExportAsync(int userId, TransactionQuery q, int maxRows, CancellationToken ct = default)
    {
        var query = Filtered(userId, q);
        var items = await query.OrderBy(t => t.Date).ThenBy(t => t.Id)
            .Take(maxRows + 1)
            .Select(t => new TransactionResponse(t.Id, t.Amount, t.Date, t.Description, t.CategoryId, t.Category!.Name, t.Category.Type))
            .ToListAsync(ct);
        if (items.Count > maxRows)
            throw ApiException.BadRequest($"Hay mas de {maxRows:N0} movimientos con estos filtros; filtra por mes para exportar.");
        return items;
    }

    /// <summary>
    /// Consulta base del listado y la exportacion. Siempre filtra por el usuario: nadie puede
    /// listar ni exportar movimientos ajenos.
    /// </summary>
    private IQueryable<Transaction> Filtered(int userId, TransactionQuery q)
    {
        var query = _db.Transactions.AsNoTracking().Where(t => t.UserId == userId);
        if (!string.IsNullOrWhiteSpace(q.Month))
        {
            var (from, to) = MonthRange(q.Month);
            query = query.Where(t => t.Date >= from && t.Date <= to);
        }
        if (q.CategoryId is not null) query = query.Where(t => t.CategoryId == q.CategoryId);
        if (q.Type is not null) query = query.Where(t => t.Category!.Type == q.Type);
        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            // LIKE en SQLite no distingue mayusculas; se escapan los comodines que escriba el usuario
            var pattern = "%" + q.Search.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            query = query.Where(t => t.Description != null && EF.Functions.Like(t.Description, pattern, "\\"));
        }
        return query;
    }

    public async Task<TransactionResponse> CreateAsync(int userId, TransactionRequest request, CancellationToken ct = default)
    {
        var category = await OwnedCategoryAsync(userId, request.CategoryId, ct);
        var tx = new Transaction
        {
            Amount = request.Amount,
            Date = request.Date,
            Description = Clean(request.Description),
            CategoryId = category.Id,
            Category = category,
            UserId = userId,
        };
        _db.Transactions.Add(tx);
        await _db.SaveChangesAsync(ct);
        return TransactionResponse.From(tx);
    }

    public async Task<TransactionResponse> UpdateAsync(int userId, int id, TransactionRequest request, CancellationToken ct = default)
    {
        var tx = await FindAsync(userId, id, ct);
        var category = await OwnedCategoryAsync(userId, request.CategoryId, ct);
        tx.Amount = request.Amount;
        tx.Date = request.Date;
        tx.Description = Clean(request.Description);
        tx.CategoryId = category.Id;
        tx.Category = category;
        await _db.SaveChangesAsync(ct);
        return TransactionResponse.From(tx);
    }

    public async Task DeleteAsync(int userId, int id, CancellationToken ct = default)
    {
        _db.Transactions.Remove(await FindAsync(userId, id, ct));
        await _db.SaveChangesAsync(ct);
    }

    private static string? Clean(string? description) =>
        string.IsNullOrWhiteSpace(description) ? null : description.Trim();

    private async Task<Transaction> FindAsync(int userId, int id, CancellationToken ct) =>
        await _db.Transactions.Include(t => t.Category).SingleOrDefaultAsync(t => t.Id == id && t.UserId == userId, ct)
        ?? throw ApiException.NotFound("Movimiento no encontrado");

    /// <summary>La categoria debe existir y pertenecer al mismo usuario (evita usar categorias ajenas).</summary>
    private async Task<Category> OwnedCategoryAsync(int userId, int categoryId, CancellationToken ct) =>
        await _db.Categories.SingleOrDefaultAsync(c => c.Id == categoryId && c.UserId == userId, ct)
        ?? throw ApiException.BadRequest("La categoria no existe o no te pertenece");

    /// <summary>"2026-11" -> (2026-11-01, 2026-11-30). Lanza 400 si el formato no es yyyy-MM.</summary>
    public static (DateOnly From, DateOnly To) MonthRange(string month)
    {
        if (!DateOnly.TryParseExact(month + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var from))
            throw ApiException.BadRequest("El mes debe tener el formato yyyy-MM (ej. 2026-11)");
        return (from, from.AddMonths(1).AddDays(-1));
    }
}
