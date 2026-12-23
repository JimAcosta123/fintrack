using System.Security.Claims;

namespace FinTrack.Api.Common;

public static class ClaimsExtensions
{
    /// <summary>Id del usuario autenticado, tomado del claim NameIdentifier del JWT.</summary>
    public static int GetUserId(this ClaimsPrincipal user)
    {
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(value, out var id) ? id : throw ApiException.Unauthorized("Token invalido");
    }
}
