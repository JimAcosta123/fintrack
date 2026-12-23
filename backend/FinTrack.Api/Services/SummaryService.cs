using System.Globalization;
using FinTrack.Api.Data;
using FinTrack.Api.DTOs;
using FinTrack.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FinTrack.Api.Services;

public class SummaryService
{
    public const int MonthsOfHistory = 6;
    private readonly AppDbContext _db;

    public SummaryService(AppDbContext db) => _db = db;

    public async Task<SummaryResponse> GetAsync(int userId, string month, CancellationToken ct = default)
    {
        var (from, to) = TransactionService.MonthRange(month);
        var historyFrom = from.AddMonths(-(MonthsOfHistory - 1));

        // Se traen solo las columnas necesarias del rango (aprovecha el indice UserId+Date)
        // y se agrupan en memoria: SQLite no soporta SUM sobre decimal sin perder precision.
        var rows = await _db.Transactions.AsNoTracking()
            .Where(t => t.UserId == userId && t.Date >= historyFrom && t.Date <= to)
            .Select(t => new { t.CategoryId, CategoryName = t.Category!.Name, t.Category.Type, t.Date, t.Amount })
            .ToListAsync(ct);

        var byCategory = rows
            .Where(r => r.Date >= from)
            .GroupBy(r => new { r.CategoryId, r.CategoryName, r.Type })
            .Select(g => new CategoryTotal(g.Key.CategoryId, g.Key.CategoryName, g.Key.Type, g.Sum(r => r.Amount)))
            .OrderByDescending(c => c.Total)
            .ToList();

        var income = byCategory.Where(c => c.Type == CategoryType.Income).Sum(c => c.Total);
        var expense = byCategory.Where(c => c.Type == CategoryType.Expense).Sum(c => c.Total);

        // Una sola pasada: totales por (mes, tipo) para el grafico de tendencia
        var totals = rows
            .GroupBy(r => (r.Date.Year, r.Date.Month, r.Type))
            .ToDictionary(g => g.Key, g => g.Sum(r => r.Amount));
        decimal TotalOf(DateOnly m, CategoryType type) => totals.GetValueOrDefault((m.Year, m.Month, type));

        var lastMonths = Enumerable.Range(0, MonthsOfHistory)
            .Select(i => historyFrom.AddMonths(i))
            .Select(m => new MonthTotal(m.ToString("yyyy-MM", CultureInfo.InvariantCulture), TotalOf(m, CategoryType.Income), TotalOf(m, CategoryType.Expense)))
            .ToList();

        return new SummaryResponse(month, income, expense, income - expense, byCategory, lastMonths);
    }
}
