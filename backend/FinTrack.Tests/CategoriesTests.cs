using System.Net;
using System.Net.Http.Json;
using FinTrack.Api.DTOs;
using FinTrack.Api.Models;
using FluentAssertions;

namespace FinTrack.Tests;

public class CategoriesTests : IClassFixture<FinTrackApiFactory>
{
    private readonly FinTrackApiFactory _factory;

    public CategoriesTests(FinTrackApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Create_ReturnsCreatedAndAppearsInList()
    {
        var client = await _factory.AuthenticatedClientAsync();

        var res = await client.PostAsJsonAsync("/api/categories", new CategoryRequest("  Mascotas ", CategoryType.Expense), TestHelpers.Json);

        res.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = (await res.Content.ReadFromJsonAsync<CategoryResponse>(TestHelpers.Json))!;
        created.Name.Should().Be("Mascotas");
        created.TransactionCount.Should().Be(0);
        (await client.CategoriesAsync()).Should().Contain(c => c.Id == created.Id);
    }

    [Fact]
    public async Task Create_DuplicateNameIgnoringCase_Returns409()
    {
        var client = await _factory.AuthenticatedClientAsync();

        // "Salario" ya existe entre las categorias por defecto
        var res = await client.PostAsJsonAsync("/api/categories", new CategoryRequest("SALARIO", CategoryType.Income), TestHelpers.Json);

        res.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await res.ReadErrorAsync()).Message.Should().Contain("SALARIO");
    }

    [Fact]
    public async Task SameNameInDifferentUsers_IsAllowed()
    {
        var alice = await _factory.AuthenticatedClientAsync();
        var bob = await _factory.AuthenticatedClientAsync();

        (await alice.PostAsJsonAsync("/api/categories", new CategoryRequest("Viajes", CategoryType.Expense), TestHelpers.Json))
            .StatusCode.Should().Be(HttpStatusCode.Created);
        (await bob.PostAsJsonAsync("/api/categories", new CategoryRequest("Viajes", CategoryType.Expense), TestHelpers.Json))
            .StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Update_RenamesAndCountsTransactions()
    {
        var client = await _factory.AuthenticatedClientAsync();
        var cat = (await client.CategoriesAsync()).Single(c => c.Name == "Transporte");
        await client.AddTransactionAsync(15, "2026-11-01", cat.Id);

        var res = await client.PutAsJsonAsync($"/api/categories/{cat.Id}", new CategoryRequest("Movilidad", CategoryType.Expense), TestHelpers.Json);

        res.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = (await res.Content.ReadFromJsonAsync<CategoryResponse>(TestHelpers.Json))!;
        updated.Name.Should().Be("Movilidad");
        updated.TransactionCount.Should().Be(1);
    }

    [Fact]
    public async Task Update_ChangeTypeWithTransactions_Returns400()
    {
        var client = await _factory.AuthenticatedClientAsync();
        var cat = (await client.CategoriesAsync()).Single(c => c.Name == "Salud");
        await client.AddTransactionAsync(40, "2026-11-01", cat.Id);

        var res = await client.PutAsJsonAsync($"/api/categories/{cat.Id}", new CategoryRequest("Salud", CategoryType.Income), TestHelpers.Json);

        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Delete_EmptyCategory_Returns204_AndOtherUsersGet404()
    {
        var owner = await _factory.AuthenticatedClientAsync();
        var intruder = await _factory.AuthenticatedClientAsync();
        var cat = (await owner.CategoriesAsync()).Single(c => c.Name == "Entretenimiento");

        (await intruder.DeleteAsync($"/api/categories/{cat.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await owner.DeleteAsync($"/api/categories/{cat.Id}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await owner.CategoriesAsync()).Should().NotContain(c => c.Id == cat.Id);
    }

    [Fact]
    public async Task DeleteCategoryWithTransactions_Returns409()
    {
        var client = await _factory.AuthenticatedClientAsync();
        var cat = (await client.CategoriesAsync())[0];
        await client.AddTransactionAsync(20, "2026-11-01", cat.Id);

        var res = await client.DeleteAsync($"/api/categories/{cat.Id}");

        res.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }
}
