using System.ComponentModel.DataAnnotations;
using FinTrack.Api.Models;

namespace FinTrack.Api.DTOs;

public record TransactionRequest(
    [Range(0.01, 1_000_000_000, ErrorMessage = "El monto debe ser mayor a 0")] decimal Amount,
    [Required] DateOnly Date,
    [MaxLength(200)] string? Description,
    [Range(1, int.MaxValue, ErrorMessage = "La categoria es obligatoria")] int CategoryId);

public record TransactionResponse(
    int Id, decimal Amount, DateOnly Date, string? Description,
    int CategoryId, string CategoryName, CategoryType Type)
{
    public static TransactionResponse From(Transaction t) =>
        new(t.Id, t.Amount, t.Date, t.Description, t.CategoryId, t.Category!.Name, t.Category.Type);
}

public record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalItems, int TotalPages);
