using System.Net;
using System.Net.Http.Json;
using FinTrack.Api.DTOs;
using FluentAssertions;

namespace FinTrack.Tests;

public class AuthTests : IClassFixture<FinTrackApiFactory>
{
    private readonly FinTrackApiFactory _factory;

    public AuthTests(FinTrackApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Register_CreatesUserWithDefaultCategories()
    {
        var client = _factory.CreateClient();

        var res = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest("Ana", "ana@test.com", "secreto123"), TestHelpers.Json);

        res.StatusCode.Should().Be(HttpStatusCode.Created);
        var auth = await res.Content.ReadFromJsonAsync<AuthResponse>(TestHelpers.Json);
        auth!.Token.Should().NotBeNullOrEmpty();
        auth.Email.Should().Be("ana@test.com");

        client.DefaultRequestHeaders.Authorization = new("Bearer", auth.Token);
        var categories = await client.CategoriesAsync();
        categories.Should().HaveCount(8);
        categories.Should().Contain(c => c.Name == "Salario" && c.Type == FinTrack.Api.Models.CategoryType.Income);
    }

    [Fact]
    public async Task Register_DuplicateEmail_Returns409()
    {
        var client = _factory.CreateClient();
        await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest("Ana", "dup@test.com", "secreto123"), TestHelpers.Json);

        var res = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest("Otra", "dup@test.com", "secreto123"), TestHelpers.Json);

        res.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Register_InvalidPayload_Returns400()
    {
        var client = _factory.CreateClient();

        var res = await client.PostAsJsonAsync("/api/auth/register", new { name = "", email = "no-es-email", password = "123" });

        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Login_WrongPassword_Returns401()
    {
        var client = _factory.CreateClient();
        await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest("Luis", "luis@test.com", "secreto123"), TestHelpers.Json);

        var res = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("luis@test.com", "incorrecta"), TestHelpers.Json);

        res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithoutToken_Returns401()
    {
        var res = await _factory.CreateClient().GetAsync("/api/transactions");

        res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
