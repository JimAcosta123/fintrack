using System.Globalization;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

namespace FinTrack.Api.Common;

/// <summary>Registro de servicios transversales; mantiene Program.cs corto y legible.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>Nombre de la politica de rate limiting aplicada a /api/auth/*.</summary>
    public const string AuthRateLimitPolicy = "auth";

    /// <summary>JWT Bearer con opciones tipadas y validadas al arrancar.</summary>
    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services, IConfiguration config)
    {
        services.AddOptions<JwtOptions>()
            .Bind(config.GetSection(JwtOptions.Section))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

        // Se configura de forma diferida para leer las opciones ya validadas (y las que sobreescriben los tests)
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((options, jwtOptions) =>
            {
                var jwt = jwtOptions.Value;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwt.Issuer,
                    ValidAudience = jwt.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
                    ClockSkew = TimeSpan.FromSeconds(30),
                };
            });

        services.AddAuthorization();
        return services;
    }

    /// <summary>
    /// Limita los intentos de login/registro por IP para frenar ataques de fuerza bruta.
    /// El limite se lee de RateLimiting:AuthPermitsPerMinute (por defecto 10).
    /// </summary>
    public static IServiceCollection AddAuthRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = (context, ct) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                    context.HttpContext.Response.Headers.RetryAfter = ((int)retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
                return new ValueTask(new ApiError(StatusCodes.Status429TooManyRequests,
                    "Demasiados intentos. Espera un minuto e intentalo de nuevo.").WriteAsync(context.HttpContext.Response, ct));
            };
            options.AddPolicy(AuthRateLimitPolicy, http =>
            {
                var permits = http.RequestServices.GetRequiredService<IConfiguration>()
                    .GetValue("RateLimiting:AuthPermitsPerMinute", 10);
                return RateLimitPartition.GetFixedWindowLimiter(
                    http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = permits,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0,
                    });
            });
        });
        return services;
    }

    /// <summary>Los errores de validacion (DataAnnotations) usan el mismo formato { status, message, errors }.</summary>
    public static IMvcBuilder AddUniformValidationErrors(this IMvcBuilder mvc) =>
        mvc.ConfigureApiBehaviorOptions(options => options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState
                .Where(kv => kv.Value is { Errors.Count: > 0 })
                .ToDictionary(
                    kv => string.IsNullOrEmpty(kv.Key) ? "body" : char.ToLowerInvariant(kv.Key[0]) + kv.Key[1..],
                    kv => kv.Value!.Errors.Select(e => string.IsNullOrEmpty(e.ErrorMessage) ? "Valor invalido" : e.ErrorMessage).ToArray());
            var message = string.Join(" ", errors.Values.SelectMany(v => v));
            return new BadRequestObjectResult(new ApiError(StatusCodes.Status400BadRequest, message, errors));
        });

    public static IServiceCollection AddSwaggerWithJwt(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "FinTrack API",
                Version = "v1",
                Description = "API de finanzas personales: categorias, movimientos y resumen mensual.",
            });
            var xml = Path.Combine(AppContext.BaseDirectory, $"{typeof(ServiceCollectionExtensions).Assembly.GetName().Name}.xml");
            if (File.Exists(xml)) options.IncludeXmlComments(xml);
            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Scheme = "bearer",
                BearerFormat = "JWT",
                Name = "Authorization",
                In = ParameterLocation.Header,
                Type = SecuritySchemeType.Http,
                Description = "Pega aqui el token devuelto por /api/auth/login",
            });
            options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", document)] = [],
            });
        });
        return services;
    }
}
