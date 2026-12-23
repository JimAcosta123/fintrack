using FinTrack.Api.Common;
using FinTrack.Api.Data;
using FinTrack.Api.DTOs;
using FinTrack.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FinTrack.Api.Services;

public class BudgetService
{
    /// <summary>Desde este porcentaje gastado el presupuesto pasa a estado Warning.</summary>
    public const decimal WarningThresholdPercent = 80m;

    private readonly AppDbContext _db;
    private readonly TimeProvider _clock;

    public BudgetService(AppDbContext db, TimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    /// <summary>Evalua todos los presupuestos del usuario contra lo gastado en el mes (yyyy-MM).</summary>
    public async Task<BudgetOverviewResponse> GetOverviewAsync(int userId, string month, CancellationToken ct = default)
    {
        var (from, to) = TransactionService.MonthRange(month);

        var budgets = await _db.Budgets.AsNoTracking()
            .Where(b => b.UserId == userId)
            .Select(b => new { b.CategoryId, CategoryName = b.Category!.Name, b.Amount })
            .ToListAsync(ct);

        var budgetedIds = budgets.Select(b => b.CategoryId).ToList();
        // Solo se leen los montos de las categorias con presupuesto; se suman en memoria para no perder precision en SQLite
        var spentRows = await _db.Transactions.AsNoTracking()
            .Where(t => t.UserId == userId && t.Date >= from && t.Date <= to && budgetedIds.Contains(t.CategoryId))
            .Select(t => new { t.CategoryId, t.Amount })
            .ToListAsync(ct);
        var spentByCategory = spentRows.GroupBy(r => r.CategoryId).ToDictionary(g => g.Key, g => g.Sum(r => r.Amount));

        var items = budgets
            .Select(b => Evaluate(b.CategoryId, b.CategoryName, b.Amount, spentByCategory.GetValueOrDefault(b.CategoryId)))
            .OrderByDescending(i => i.PercentUsed)
            .ThenBy(i => i.CategoryName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        return new BudgetOverviewResponse(
            month,
            items.Sum(i => i.Amount),
            items.Sum(i => i.Spent),
            items.Count(i => i.Status == BudgetStatus.Warning),
            items.Count(i => i.Status == BudgetStatus.Exceeded),
            items);
    }

    /// <summary>Crea o actualiza el limite de una categoria de gasto del usuario. Devuelve su estado en el mes actual.</summary>
    public async Task<BudgetResponse> SetAsync(int userId, int categoryId, BudgetRequest request, CancellationToken ct = default)
    {
        var category = await _db.Categories
            .Include(c => c.Budget)
            .SingleOrDefaultAsync(c => c.Id == categoryId && c.UserId == userId, ct)
            ?? throw ApiException.NotFound("Categoria no encontrada");
        if (category.Type != CategoryType.Expense)
            throw ApiException.BadRequest("Solo las categorias de gasto pueden tener presupuesto");

        var now = _clock.GetUtcNow().UtcDateTime;
        if (category.Budget is null)
        {
            category.Budget = new Budget { Amount = request.Amount, UserId = userId, CreatedAt = now, UpdatedAt = now };
        }
        else
        {
            category.Budget.Amount = request.Amount;
            category.Budget.UpdatedAt = now;
        }

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Dos peticiones simultaneas crearon el mismo presupuesto: el indice unico rechaza la segunda
            throw ApiException.Conflict("El presupuesto se modifico al mismo tiempo desde otro lugar; vuelve a intentarlo");
        }

        var (from, to) = TransactionService.MonthRange(CurrentMonth());
        var spent = (await _db.Transactions.AsNoTracking()
                .Where(t => t.CategoryId == categoryId && t.Date >= from && t.Date <= to)
                .Select(t => t.Amount)
                .ToListAsync(ct))
            .Sum();
        return Evaluate(category.Id, category.Name, request.Amount, spent);
    }

    public async Task DeleteAsync(int userId, int categoryId, CancellationToken ct = default)
    {
        var budget = await _db.Budgets.SingleOrDefaultAsync(b => b.CategoryId == categoryId && b.UserId == userId, ct)
            ?? throw ApiException.NotFound("Esa categoria no tiene presupuesto");
        _db.Budgets.Remove(budget);
        await _db.SaveChangesAsync(ct);
    }

    public string CurrentMonth() => _clock.GetLocalNow().ToString("yyyy-MM", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Calcula restante, porcentaje y estado. Es publica y pura para poder probarla de forma aislada.</summary>
    public static BudgetResponse Evaluate(int categoryId, string categoryName, decimal amount, decimal spent)
    {
        var percent = amount > 0 ? Math.Round(spent / amount * 100m, 1, MidpointRounding.AwayFromZero) : 0m;
        var status = spent > amount ? BudgetStatus.Exceeded
            : percent >= WarningThresholdPercent ? BudgetStatus.Warning
            : BudgetStatus.Ok;
        return new BudgetResponse(categoryId, categoryName, amount, spent, amount - spent, percent, status);
    }
}
