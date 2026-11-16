using System.ComponentModel.DataAnnotations;
using FinTrack.Api.Models;

namespace FinTrack.Api.DTOs;

public record CategoryRequest(
    [Required, MaxLength(60)] string Name,
    [Required, EnumDataType(typeof(CategoryType))] CategoryType Type);

public record CategoryResponse(int Id, string Name, CategoryType Type)
{
    public static CategoryResponse From(Category c) => new(c.Id, c.Name, c.Type);
}
