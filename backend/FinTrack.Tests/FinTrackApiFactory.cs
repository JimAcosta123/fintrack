using FinTrack.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FinTrack.Tests;

/// <summary>
/// Levanta la API completa en memoria usando una base SQLite in-memory
/// (una conexion abierta durante toda la vida de la factory).
/// </summary>
public class FinTrackApiFactory : WebApplicationFactory<Program>
{
    public const string TestJwtKey = "clave-de-pruebas-de-integracion-0123456789-abcdef";

    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    /// <summary>Limite de login/registro por minuto. Alto por defecto para que los tests no choquen con el rate limiter.</summary>
    protected virtual int AuthPermitsPerMinute => 10_000;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Jwt:Key", TestJwtKey);
        builder.UseSetting("RateLimiting:AuthPermitsPerMinute", AuthPermitsPerMinute.ToString());
        builder.ConfigureServices(services =>
        {
            var descriptor = services.Single(d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
            services.Remove(descriptor);

            _connection.Open();
            services.AddDbContext<AppDbContext>(options => options.UseSqlite(_connection));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) _connection.Dispose();
    }
}

/// <summary>Factory con un limite bajo, para probar que el rate limiting responde 429.</summary>
public class StrictRateLimitApiFactory : FinTrackApiFactory
{
    protected override int AuthPermitsPerMinute => 3;
}
