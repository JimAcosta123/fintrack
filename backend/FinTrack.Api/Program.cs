using System.Text.Json.Serialization;
using FinTrack.Api.Common;
using FinTrack.Api.Data;
using FinTrack.Api.Services;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// --- Base de datos (SQLite por defecto; la cadena se puede sobreescribir con ConnectionStrings__DefaultConnection) ---
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<TokenService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<CategoryService>();
builder.Services.AddScoped<TransactionService>();
builder.Services.AddScoped<SummaryService>();
builder.Services.AddScoped<BudgetService>();

builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddAuthRateLimiting();
builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>("database");

// Detras de un proxy inverso (nginx en docker-compose) la IP real del cliente llega en X-Forwarded-For;
// sin esto, el rate limiting veria a todos los usuarios con la IP del proxy.
var behindProxy = builder.Configuration.GetValue<bool>("ReverseProxy:Enabled");
if (behindProxy)
{
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.ForwardLimit = 1;
        // La red de Docker no es conocida de antemano; la API solo debe ser accesible a traves del proxy
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
    });
}

builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? ["http://localhost:5173"])
          .AllowAnyHeader().AllowAnyMethod()
          // El frontend lee el nombre del archivo exportado de esta cabecera
          .WithExposedHeaders("Content-Disposition")));

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
    .AddUniformValidationErrors();

builder.Services.AddSwaggerWithJwt();

var app = builder.Build();

// Aplica las migraciones pendientes al arrancar (crea el archivo SQLite si no existe)
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

if (behindProxy) app.UseForwardedHeaders();

app.UseMiddleware<ErrorHandlingMiddleware>();

if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Swagger:Enabled"))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// Health check que tambien verifica la conexion a la base de datos (lo usa docker-compose)
app.MapHealthChecks("/api/health", new HealthCheckOptions
{
    ResponseWriter = (context, report) => context.Response.WriteAsJsonAsync(new
    {
        status = report.Status == HealthStatus.Healthy ? "ok" : "unhealthy",
        service = "fintrack-api",
        checks = report.Entries.ToDictionary(e => e.Key, e => e.Value.Status.ToString()),
    }),
});

app.Run();

/// <summary>Permite que los tests de integracion referencien la aplicacion (WebApplicationFactory).</summary>
public partial class Program { }
