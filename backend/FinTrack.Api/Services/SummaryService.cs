using FinTrack.Api.Data;
using FinTrack.Api.DTOs;
using FinTrack.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FinTrack.Api.Services;

public class SummaryService
{
    private const int MonthsOfHistory = 6;
    private readonly AppDbContext _db;

    public SummaryService(AppDbContext db) => _db = db;

    public async Task<SummaryResponse> GetAsync(int userId, string month)
    {
        var (from, to) = TransactionService.MonthRange(month);
        var historyFrom = from.AddMonths(-(MonthsOfHistory - 1));

        // Se traen las filas del rango (pocas: son los movimientos de un usuario en 6 meses)
        // y se agrupan en memoria. SQLite no soporta SUM sobre decimal en SQL y asi
        // evitamos perder precision convirtiendo a double.
        var rows = await _db.Transactions
            .Where(t => t.UserId == userId && t.Date >= historyFrom && t.Date <= to)
            .Select(t => new { t.CategoryId, CategoryName = t.Category!.Name, t.Category.Type, t.Date, t.Amount })
            .ToListAsync();

        var monthRows = rows.Where(r => r.Date >= from).ToList();

        var byCategory = monthRows
            .GroupBy(r => new { r.CategoryId, r.CategoryName, r.Type })
            .Select(g => new CategoryTotal(g.Key.CategoryId, g.Key.CategoryName, g.Key.Type, g.Sum(r => r.Amount)))
            .OrderByDescending(c => c.Total)
            .ToList();

        var income = byCategory.Where(c => c.Type == CategoryType.Income).Sum(c => c.Total);
        var expense = byCategory.Where(c => c.Type == CategoryType.Expense).Sum(c => c.Total);

        // Tendencia de los ultimos meses (incluido el consultado) para el grafico de barras
        var lastMonths = Enumerable.Range(0, MonthsOfHistory)
            .Select(i => historyFrom.AddMonths(i))
            .Select(m => new MonthTotal(
                m.ToString("yyyy-MM"),
                rows.Where(r => r.Date.Year == m.Year && r.Date.Month == m.Month && r.Type == CategoryType.Income).Sum(r => r.Amount),
                rows.Where(r => r.Date.Year == m.Year && r.Date.Month == m.Month && r.Type == CategoryType.Expense).Sum(r => r.Amount)))
            .ToList();

        return new SummaryResponse(month, income, expense, income - expense, byCategory, lastMonths);
    }
}
