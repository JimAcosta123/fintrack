using FinTrack.Api.Common;
using FinTrack.Api.Data;
using FinTrack.Api.DTOs;
using FinTrack.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FinTrack.Api.Services;

public class AuthService
{
    private static readonly (string Name, CategoryType Type)[] DefaultCategories =
    {
        ("Salario", CategoryType.Income),
        ("Otros ingresos", CategoryType.Income),
        ("Alimentacion", CategoryType.Expense),
        ("Transporte", CategoryType.Expense),
        ("Vivienda", CategoryType.Expense),
        ("Salud", CategoryType.Expense),
        ("Entretenimiento", CategoryType.Expense),
        ("Otros gastos", CategoryType.Expense),
    };

    private readonly AppDbContext _db;
    private readonly TokenService _tokens;

    public AuthService(AppDbContext db, TokenService tokens)
    {
        _db = db;
        _tokens = tokens;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await _db.Users.AnyAsync(u => u.Email == email))
            throw ApiException.Conflict("Ya existe una cuenta con ese email");

        var user = new User
        {
            Name = request.Name.Trim(),
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
        };
        // Cada usuario nuevo arranca con un set de categorias listo para usar
        user.Categories.AddRange(DefaultCategories.Select(c => new Category { Name = c.Name, Type = c.Type }));

        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        return new AuthResponse(_tokens.CreateToken(user), user.Name, user.Email);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.SingleOrDefaultAsync(u => u.Email == email);
        if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            throw new ApiException(401, "Credenciales invalidas");

        return new AuthResponse(_tokens.CreateToken(user), user.Name, user.Email);
    }
}
