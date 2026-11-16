using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FinTrack.Api.DTOs;

namespace FinTrack.Tests;

public static class TestHelpers
{
    /// <summary>Mismas opciones que usa la API: camelCase y enums como texto.</summary>
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private static int _counter;

    /// <summary>Registra un usuario nuevo y devuelve un cliente HTTP ya autenticado.</summary>
    public static async Task<HttpClient> AuthenticatedClientAsync(this FinTrackApiFactory factory, string? email = null)
    {
        var client = factory.CreateClient();
        email ??= $"user{Interlocked.Increment(ref _counter)}@test.com";
        var res = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest("Usuario Test", email, "secreto123"), TestHelpers.Json);
        res.EnsureSuccessStatusCode();
        var auth = (await res.Content.ReadFromJsonAsync<AuthResponse>(TestHelpers.Json))!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
        return client;
    }

    public static async Task<List<CategoryResponse>> CategoriesAsync(this HttpClient client) =>
        (await client.GetFromJsonAsync<List<CategoryResponse>>("/api/categories", TestHelpers.Json))!;
}
