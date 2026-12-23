using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FinTrack.Api.DTOs;
using FluentAssertions;

namespace FinTrack.Tests;

/// <summary>Cuerpo de error uniforme que devuelve la API.</summary>
public record ErrorBody(int Status, string Message, Dictionary<string, string[]>? Errors);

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
        var res = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest("Usuario Test", email, "secreto123"), Json);
        res.EnsureSuccessStatusCode();
        var auth = (await res.Content.ReadFromJsonAsync<AuthResponse>(Json))!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
        return client;
    }

    public static async Task<List<CategoryResponse>> CategoriesAsync(this HttpClient client) =>
        (await client.GetFromJsonAsync<List<CategoryResponse>>("/api/categories", Json))!;

    /// <summary>Crea un movimiento y verifica que la API responda 201.</summary>
    public static async Task<TransactionResponse> AddTransactionAsync(
        this HttpClient client, decimal amount, string date, int categoryId, string? description = null)
    {
        var res = await client.PostAsJsonAsync("/api/transactions",
            new TransactionRequest(amount, DateOnly.Parse(date, CultureInfo.InvariantCulture), description, categoryId), Json);
        res.StatusCode.Should().Be(HttpStatusCode.Created, await res.Content.ReadAsStringAsync());
        return (await res.Content.ReadFromJsonAsync<TransactionResponse>(Json))!;
    }

    public static async Task<ErrorBody> ReadErrorAsync(this HttpResponseMessage res) =>
        (await res.Content.ReadFromJsonAsync<ErrorBody>(Json))!;
}
