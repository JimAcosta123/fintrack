using FinTrack.Api.Models;

namespace FinTrack.Api.DTOs;

public record CategoryTotal(int CategoryId, string Name, CategoryType Type, decimal Total);

public record MonthTotal(string Month, decimal Income, decimal Expense);

public record SummaryResponse(
    string Month,
    decimal TotalIncome,
    decimal TotalExpense,
    decimal Balance,
    IReadOnlyList<CategoryTotal> ByCategory,
    IReadOnlyList<MonthTotal> LastMonths);
