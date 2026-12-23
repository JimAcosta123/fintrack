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

    public async Task<List<CategoryResponse>> ListAsync(int userId, CancellationToken ct = default) =>
        await _db.Categories.AsNoTracking()
            .Where(c => c.UserId == userId)
            .OrderBy(c => c.Type).ThenBy(c => c.Name)
            .Select(c => new CategoryResponse(c.Id, c.Name, c.Type, c.Transactions.Count))
            .ToListAsync(ct);

    public async Task<CategoryResponse> CreateAsync(int userId, CategoryRequest request, CancellationToken ct = default)
    {
        var name = request.Name.Trim();
        await EnsureUniqueNameAsync(userId, name, excludeId: null, ct);

        var category = new Category { Name = name, Type = request.Type, UserId = userId };
        _db.Categories.Add(category);
        await SaveAsync(userId, name, ct);
        return CategoryResponse.From(category, transactionCount: 0);
    }

    public async Task<CategoryResponse> UpdateAsync(int userId, int id, CategoryRequest request, CancellationToken ct = default)
    {
        var category = await FindAsync(userId, id, ct);
        var name = request.Name.Trim();
        await EnsureUniqueNameAsync(userId, name, excludeId: id, ct);

        var transactionCount = await _db.Transactions.CountAsync(t => t.CategoryId == id, ct);
        if (category.Type != request.Type && transactionCount > 0)
            throw ApiException.BadRequest("No puedes cambiar el tipo de una categoria que ya tiene movimientos");
        if (request.Type != CategoryType.Expense && await _db.Budgets.AnyAsync(b => b.CategoryId == id, ct))
            throw ApiException.BadRequest("Quita el presupuesto de la categoria antes de convertirla en ingreso");

        category.Name = name;
        category.Type = request.Type;
        await SaveAsync(userId, name, ct);
        return CategoryResponse.From(category, transactionCount);
    }

    public async Task DeleteAsync(int userId, int id, CancellationToken ct = default)
    {
        var category = await FindAsync(userId, id, ct);
        if (await _db.Transactions.AnyAsync(t => t.CategoryId == id, ct))
            throw ApiException.Conflict("La categoria tiene movimientos asociados; elimina o reasigna esos movimientos primero");

        _db.Categories.Remove(category);
        await _db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Los nombres no distinguen mayusculas ("Comida" = "comida"): la columna usa collation NOCASE,
    /// asi que tanto esta comparacion como el indice unico (UserId, Name) se resuelven en la base de datos.
    /// </summary>
    private async Task EnsureUniqueNameAsync(int userId, string name, int? excludeId, CancellationToken ct)
    {
        if (await _db.Categories.AnyAsync(c => c.UserId == userId && c.Name == name && c.Id != excludeId, ct))
            throw DuplicateName(name);
    }

    private async Task SaveAsync(int userId, string name, CancellationToken ct)
    {
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Carrera entre dos peticiones simultaneas: el indice unico (UserId, Name) rechaza la segunda
            if (await _db.Categories.AsNoTracking().AnyAsync(c => c.UserId == userId && c.Name == name, ct)) throw DuplicateName(name);
            throw;
        }
    }

    private static ApiException DuplicateName(string name) => ApiException.Conflict($"Ya tienes una categoria llamada \"{name}\"");

    private async Task<Category> FindAsync(int userId, int id, CancellationToken ct) =>
        await _db.Categories.SingleOrDefaultAsync(c => c.Id == id && c.UserId == userId, ct)
        ?? throw ApiException.NotFound("Categoria no encontrada");
}
