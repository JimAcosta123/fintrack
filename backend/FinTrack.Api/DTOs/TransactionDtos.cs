using System.ComponentModel.DataAnnotations;
using FinTrack.Api.Models;

namespace FinTrack.Api.DTOs;

public record TransactionRequest(
    [Range(typeof(decimal), "0.01", "1000000000", ErrorMessage = "El monto debe estar entre 0.01 y 1,000,000,000")] decimal Amount,
    [Required(ErrorMessage = "La fecha es obligatoria")] DateOnly Date,
    [MaxLength(200, ErrorMessage = "La descripcion admite como maximo 200 caracteres")] string? Description,
    [Range(1, int.MaxValue, ErrorMessage = "La categoria es obligatoria")] int CategoryId);

public record TransactionResponse(
    int Id, decimal Amount, DateOnly Date, string? Description,
    int CategoryId, string CategoryName, CategoryType Type)
{
    public static TransactionResponse From(Transaction t) =>
        new(t.Id, t.Amount, t.Date, t.Description, t.CategoryId, t.Category!.Name, t.Category.Type);
}

public record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalItems, int TotalPages);
