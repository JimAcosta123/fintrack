using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FinTrack.Api.DTOs;
using FluentAssertions;

namespace FinTrack.Tests;

public class InfrastructureTests : IClassFixture<FinTrackApiFactory>
{
    private readonly FinTrackApiFactory _factory;

    public InfrastructureTests(FinTrackApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Health_ChecksDatabase()
    {
        var res = await _factory.CreateClient().GetAsync("/api/health");

        res.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("status").GetString().Should().Be("ok");
        body.GetProperty("checks").GetProperty("database").GetString().Should().Be("Healthy");
    }

    [Fact]
    public async Task UnknownTransaction_Returns404WithUniformBody()
    {
        var client = await _factory.AuthenticatedClientAsync();

        var res = await client.DeleteAsync("/api/transactions/999999");

        res.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var error = await res.ReadErrorAsync();
        error.Status.Should().Be(404);
        error.Message.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task TamperedToken_Returns401()
    {
        var client = await _factory.AuthenticatedClientAsync();
        var token = client.DefaultRequestHeaders.Authorization!.Parameter!;
        client.DefaultRequestHeaders.Authorization = new("Bearer", token[..^4] + "AAAA");

        var res = await client.GetAsync("/api/categories");

        res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}

public class RateLimitTests : IClassFixture<StrictRateLimitApiFactory>
{
    private readonly StrictRateLimitApiFactory _factory;

    public RateLimitTests(StrictRateLimitApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Login_TooManyAttempts_Returns429()
    {
        var client = _factory.CreateClient();
        var attempt = new LoginRequest("nadie@test.com", "incorrecta");

        for (var i = 0; i < 3; i++)
            (await client.PostAsJsonAsync("/api/auth/login", attempt, TestHelpers.Json)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var blocked = await client.PostAsJsonAsync("/api/auth/login", attempt, TestHelpers.Json);
        blocked.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        (await blocked.ReadErrorAsync()).Status.Should().Be(429);
    }
}
