using System.Text.Json;
using System.Text.Json.Serialization;

namespace FinTrack.Api.Common;

/// <summary>Formato unico de error de la API: { status, message, errors? }.</summary>
public sealed record ApiError(int Status, string Message, IDictionary<string, string[]>? Errors = null)
{
    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public Task WriteAsync(HttpResponse response, CancellationToken ct = default)
    {
        response.StatusCode = Status;
        response.ContentType = "application/json; charset=utf-8";
        return response.WriteAsJsonAsync(this, JsonOptions, ct);
    }
}
