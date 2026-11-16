using System.Globalization;
using FinTrack.Api.Common;
using FinTrack.Api.Data;
using FinTrack.Api.DTOs;
using FinTrack.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FinTrack.Api.Services;

public class TransactionService
{
    private readonly AppDbContext _db;

    public TransactionService(AppDbContext db) => _db = db;

    public async Task<PagedResponse<TransactionResponse>> ListAsync(
        int userId, string? month, int? categoryId, CategoryType? type, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.Transactions.Include(t => t.Category).Where(t => t.UserId == userId);
        if (month is not null)
        {
            var (from, to) = MonthRange(month);
            query = query.Where(t => t.Date >= from && t.Date <= to);
        }
        if (categoryId is not null) query = query.Where(t => t.CategoryId == categoryId);
        if (type is not null) query = query.Where(t => t.Category!.Type == type);

        var total = await query.CountAsync();
        var items = await query.OrderByDescending(t => t.Date).ThenByDescending(t => t.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(t => TransactionResponse.From(t))
            .ToListAsync();

        return new PagedResponse<TransactionResponse>(items, page, pageSize, total, (int)Math.Ceiling(total / (double)pageSize));
    }

    public async Task<TransactionResponse> CreateAsync(int userId, TransactionRequest request)
    {
        var category = await OwnedCategoryAsync(userId, request.CategoryId);
        var tx = new Transaction
        {
            Amount = request.Amount,
            Date = request.Date,
            Description = request.Description?.Trim(),
            CategoryId = category.Id,
            Category = category,
            UserId = userId,
        };
        _db.Transactions.Add(tx);
        await _db.SaveChangesAsync();
        return TransactionResponse.From(tx);
    }

    public async Task<TransactionResponse> UpdateAsync(int userId, int id, TransactionRequest request)
    {
        var tx = await FindAsync(userId, id);
        var category = await OwnedCategoryAsync(userId, request.CategoryId);
        tx.Amount = request.Amount;
        tx.Date = request.Date;
        tx.Description = request.Description?.Trim();
        tx.CategoryId = category.Id;
        tx.Category = category;
        await _db.SaveChangesAsync();
        return TransactionResponse.From(tx);
    }

    public async Task DeleteAsync(int userId, int id)
    {
        _db.Transactions.Remove(await FindAsync(userId, id));
        await _db.SaveChangesAsync();
    }

    private async Task<Transaction> FindAsync(int userId, int id) =>
        await _db.Transactions.Include(t => t.Category).SingleOrDefaultAsync(t => t.Id == id && t.UserId == userId)
        ?? throw ApiException.NotFound("Movimiento no encontrado");

    /// <summary>La categoria debe existir y pertenecer al mismo usuario (evita usar categorias ajenas).</summary>
    private async Task<Category> OwnedCategoryAsync(int userId, int categoryId) =>
        await _db.Categories.SingleOrDefaultAsync(c => c.Id == categoryId && c.UserId == userId)
        ?? throw ApiException.BadRequest("La categoria no existe o no te pertenece");

    public static (DateOnly From, DateOnly To) MonthRange(string month)
    {
        if (!DateOnly.TryParseExact(month + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var from))
            throw ApiException.BadRequest("El mes debe tener el formato yyyy-MM (ej. 2026-11)");
        return (from, from.AddMonths(1).AddDays(-1));
    }
}
