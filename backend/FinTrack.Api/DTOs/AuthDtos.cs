using System.ComponentModel.DataAnnotations;

namespace FinTrack.Api.DTOs;

public record RegisterRequest(
    [Required(ErrorMessage = "El nombre es obligatorio"), MaxLength(100, ErrorMessage = "El nombre admite como maximo 100 caracteres")] string Name,
    [Required(ErrorMessage = "El email es obligatorio"), EmailAddress(ErrorMessage = "El email no es valido"), MaxLength(150)] string Email,
    // BCrypt solo usa los primeros 72 bytes, por eso el maximo
    [Required(ErrorMessage = "La contrasena es obligatoria"), MinLength(8, ErrorMessage = "La contrasena debe tener al menos 8 caracteres"), MaxLength(72, ErrorMessage = "La contrasena admite como maximo 72 caracteres")] string Password);

public record LoginRequest(
    [Required(ErrorMessage = "El email es obligatorio"), EmailAddress(ErrorMessage = "El email no es valido")] string Email,
    [Required(ErrorMessage = "La contrasena es obligatoria")] string Password);

public record AuthResponse(string Token, string Name, string Email);
