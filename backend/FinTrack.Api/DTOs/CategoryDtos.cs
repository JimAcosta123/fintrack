using System.ComponentModel.DataAnnotations;
using FinTrack.Api.Models;

namespace FinTrack.Api.DTOs;

public record CategoryRequest(
    [Required(ErrorMessage = "El nombre es obligatorio"), MaxLength(60, ErrorMessage = "El nombre admite como maximo 60 caracteres")] string Name,
    [Required, EnumDataType(typeof(CategoryType), ErrorMessage = "El tipo debe ser Income o Expense")] CategoryType Type);

/// <summary>Categoria con la cantidad de movimientos (el frontend la usa para saber si se puede borrar).</summary>
public record CategoryResponse(int Id, string Name, CategoryType Type, int TransactionCount)
{
    public static CategoryResponse From(Category c, int transactionCount) => new(c.Id, c.Name, c.Type, transactionCount);
}
