using System.ComponentModel.DataAnnotations;
using FinTrack.Api.Models;

namespace FinTrack.Api.DTOs;

/// <summary>Crea o actualiza el limite mensual de una categoria de gasto.</summary>
public record BudgetRequest(
    [Range(typeof(decimal), "0.01", "1000000000", ErrorMessage = "El presupuesto debe estar entre 0.01 y 1,000,000,000")] decimal Amount);

/// <summary>Presupuesto de una categoria y cuanto se gasto en el mes consultado.</summary>
/// <param name="CategoryId">Categoria de gasto.</param>
/// <param name="CategoryName">Nombre de la categoria.</param>
/// <param name="Amount">Limite mensual.</param>
/// <param name="Spent">Gastado en el mes consultado.</param>
/// <param name="Status">Ok, Warning (desde 80%) o Exceeded (mas de 100%).</param>
/// <param name="Remaining">Lo que queda por gastar; negativo si se supero el limite.</param>
/// <param name="PercentUsed">Porcentaje gastado del limite, con un decimal (puede superar 100).</param>
public record BudgetResponse(
    int CategoryId,
    string CategoryName,
    decimal Amount,
    decimal Spent,
    decimal Remaining,
    decimal PercentUsed,
    BudgetStatus Status);

/// <summary>Todos los presupuestos del usuario evaluados para un mes.</summary>
public record BudgetOverviewResponse(
    string Month,
    decimal TotalBudgeted,
    decimal TotalSpent,
    int WarningCount,
    int ExceededCount,
    IReadOnlyList<BudgetResponse> Items);
