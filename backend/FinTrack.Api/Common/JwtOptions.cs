using System.ComponentModel.DataAnnotations;

namespace FinTrack.Api.Common;

/// <summary>Configuracion del JWT (seccion "Jwt"). Se valida al arrancar: la API no inicia con una clave debil o ausente.</summary>
public sealed class JwtOptions
{
    public const string Section = "Jwt";

    /// <summary>Clave HMAC-SHA256. En produccion se inyecta por variable de entorno (Jwt__Key).</summary>
    [Required(ErrorMessage = "Falta Jwt:Key (usa la variable de entorno Jwt__Key)")]
    [MinLength(32, ErrorMessage = "Jwt:Key debe tener al menos 32 caracteres")]
    public string Key { get; init; } = string.Empty;

    [Required] public string Issuer { get; init; } = "FinTrack";

    [Required] public string Audience { get; init; } = "FinTrackClient";

    [Range(5, 43_200)] public int ExpiresInMinutes { get; init; } = 1440;
}
