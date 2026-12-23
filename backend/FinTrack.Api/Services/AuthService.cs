using FinTrack.Api.Common;
using FinTrack.Api.Data;
using FinTrack.Api.DTOs;
using FinTrack.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FinTrack.Api.Services;

public class AuthService
{
    private static readonly (string Name, CategoryType Type)[] DefaultCategories =
    [
        ("Salario", CategoryType.Income),
        ("Otros ingresos", CategoryType.Income),
        ("Alimentacion", CategoryType.Expense),
        ("Transporte", CategoryType.Expense),
        ("Vivienda", CategoryType.Expense),
        ("Salud", CategoryType.Expense),
        ("Entretenimiento", CategoryType.Expense),
        ("Otros gastos", CategoryType.Expense),
    ];

    /// <summary>
    /// Hash valido precalculado: si el email no existe igual se ejecuta BCrypt.Verify,
    /// asi el tiempo de respuesta no revela que cuentas existen.
    /// </summary>
    private static readonly string DummyHash = BCrypt.Net.BCrypt.HashPassword("fintrack-dummy-password");

    private readonly AppDbContext _db;
    private readonly TokenService _tokens;

    public AuthService(AppDbContext db, TokenService tokens)
    {
        _db = db;
        _tokens = tokens;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        var email = NormalizeEmail(request.Email);
        if (await _db.Users.AnyAsync(u => u.Email == email, ct))
            throw DuplicateEmail();

        var user = new User
        {
            Name = request.Name.Trim(),
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
        };
        // Cada usuario nuevo arranca con un set de categorias listo para usar
        user.Categories.AddRange(DefaultCategories.Select(c => new Category { Name = c.Name, Type = c.Type }));

        _db.Users.Add(user);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Dos registros simultaneos con el mismo email: el indice unico rechaza el segundo
            if (await _db.Users.AsNoTracking().AnyAsync(u => u.Email == email, ct)) throw DuplicateEmail();
            throw;
        }
        return new AuthResponse(_tokens.CreateToken(user), user.Name, user.Email);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var email = NormalizeEmail(request.Email);
        var user = await _db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Email == email, ct);
        var passwordOk = BCrypt.Net.BCrypt.Verify(request.Password, user?.PasswordHash ?? DummyHash);
        if (user is null || !passwordOk)
            throw ApiException.Unauthorized("Credenciales invalidas");

        return new AuthResponse(_tokens.CreateToken(user), user.Name, user.Email);
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private static ApiException DuplicateEmail() => ApiException.Conflict("Ya existe una cuenta con ese email");
}
