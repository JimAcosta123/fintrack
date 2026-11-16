using FinTrack.Api.Common;
using FinTrack.Api.Data;
using FinTrack.Api.DTOs;
using FinTrack.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FinTrack.Api.Services;

public class CategoryService
{
    private readonly AppDbContext _db;

    public CategoryService(AppDbContext db) => _db = db;

    public async Task<List<CategoryResponse>> ListAsync(int userId) =>
        await _db.Categories.Where(c => c.UserId == userId)
            .OrderBy(c => c.Type).ThenBy(c => c.Name)
            .Select(c => new CategoryResponse(c.Id, c.Name, c.Type))
            .ToListAsync();

    public async Task<CategoryResponse> CreateAsync(int userId, CategoryRequest request)
    {
        var name = request.Name.Trim();
        if (await _db.Categories.AnyAsync(c => c.UserId == userId && c.Name == name))
            throw ApiException.Conflict($"Ya tienes una categoria llamada \"{name}\"");

        var category = new Category { Name = name, Type = request.Type, UserId = userId };
        _db.Categories.Add(category);
        await _db.SaveChangesAsync();
        return CategoryResponse.From(category);
    }

    public async Task<CategoryResponse> UpdateAsync(int userId, int id, CategoryRequest request)
    {
        var category = await FindAsync(userId, id);
        var name = request.Name.Trim();
        if (await _db.Categories.AnyAsync(c => c.UserId == userId && c.Name == name && c.Id != id))
            throw ApiException.Conflict($"Ya tienes una categoria llamada \"{name}\"");
        if (category.Type != request.Type && await _db.Transactions.AnyAsync(t => t.CategoryId == id))
            throw ApiException.BadRequest("No puedes cambiar el tipo de una categoria que ya tiene movimientos");

        category.Name = name;
        category.Type = request.Type;
        await _db.SaveChangesAsync();
        return CategoryResponse.From(category);
    }

    public async Task DeleteAsync(int userId, int id)
    {
        var category = await FindAsync(userId, id);
        if (await _db.Transactions.AnyAsync(t => t.CategoryId == id))
            throw ApiException.Conflict("La categoria tiene movimientos asociados; elimina o reasigna esos movimientos primero");

        _db.Categories.Remove(category);
        await _db.SaveChangesAsync();
    }

    private async Task<Category> FindAsync(int userId, int id) =>
        await _db.Categories.SingleOrDefaultAsync(c => c.Id == id && c.UserId == userId)
        ?? throw ApiException.NotFound("Categoria no encontrada");
}
