using System.Net;
using System.Net.Http.Json;
using FinTrack.Api.DTOs;
using FinTrack.Api.Models;
using FluentAssertions;

namespace FinTrack.Tests;

public class TransactionsTests : IClassFixture<FinTrackApiFactory>
{
    private readonly FinTrackApiFactory _factory;

    public TransactionsTests(FinTrackApiFactory factory) => _factory = factory;

    private static async Task<TransactionResponse> AddAsync(HttpClient client, decimal amount, string date, int categoryId, string? desc = null)
    {
        var res = await client.PostAsJsonAsync("/api/transactions",
            new TransactionRequest(amount, DateOnly.Parse(date), desc, categoryId));
        res.StatusCode.Should().Be(HttpStatusCode.Created, await res.Content.ReadAsStringAsync());
        return (await res.Content.ReadFromJsonAsync<TransactionResponse>(TestHelpers.Json))!;
    }

    [Fact]
    public async Task CreateAndList_FiltersByMonth()
    {
        var client = await _factory.AuthenticatedClientAsync();
        var cats = await client.CategoriesAsync();
        var salario = cats.Single(c => c.Name == "Salario");
        var comida = cats.Single(c => c.Name == "Alimentacion");

        await AddAsync(client, 3000, "2026-11-01", salario.Id, "Sueldo");
        await AddAsync(client, 120.50m, "2026-11-05", comida.Id, "Mercado");
        await AddAsync(client, 80, "2026-10-28", comida.Id, "Mes pasado");

        var page = await client.GetFromJsonAsync<PagedResponse<TransactionResponse>>("/api/transactions?month=2026-11", TestHelpers.Json);

        page!.TotalItems.Should().Be(2);
        page.Items.Should().BeInDescendingOrder(t => t.Date);
        page.Items.Should().OnlyContain(t => t.Date.Month == 11);
        page.Items.First(t => t.Description == "Mercado").Type.Should().Be(CategoryType.Expense);
    }

    [Fact]
    public async Task Summary_ComputesTotalsBalanceAndCategoryBreakdown()
    {
        var client = await _factory.AuthenticatedClientAsync();
        var cats = await client.CategoriesAsync();
        var salario = cats.Single(c => c.Name == "Salario");
        var comida = cats.Single(c => c.Name == "Alimentacion");
        var transporte = cats.Single(c => c.Name == "Transporte");

        await AddAsync(client, 2500, "2026-09-01", salario.Id);
        await AddAsync(client, 300, "2026-09-10", comida.Id);
        await AddAsync(client, 200, "2026-09-11", comida.Id);
        await AddAsync(client, 50, "2026-09-12", transporte.Id);
        await AddAsync(client, 999, "2026-08-15", comida.Id); // otro mes: no entra en los totales

        var summary = await client.GetFromJsonAsync<SummaryResponse>("/api/summary?month=2026-09", TestHelpers.Json);

        summary!.TotalIncome.Should().Be(2500);
        summary.TotalExpense.Should().Be(550);
        summary.Balance.Should().Be(1950);
        summary.ByCategory.Should().HaveCount(3);
        summary.ByCategory.First().Name.Should().Be("Salario");
        summary.ByCategory.Single(c => c.Name == "Alimentacion").Total.Should().Be(500);
        summary.LastMonths.Should().HaveCount(6);
        summary.LastMonths.Last().Month.Should().Be("2026-09");
        summary.LastMonths.Single(m => m.Month == "2026-08").Expense.Should().Be(999);
    }

    [Fact]
    public async Task Summary_InvalidMonth_Returns400()
    {
        var client = await _factory.AuthenticatedClientAsync();

        var res = await client.GetAsync("/api/summary?month=noviembre");

        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UsersCannotSeeOrUseEachOthersData()
    {
        var alice = await _factory.AuthenticatedClientAsync();
        var bob = await _factory.AuthenticatedClientAsync();
        var aliceCat = (await alice.CategoriesAsync()).First();
        var tx = await AddAsync(alice, 10, "2026-11-02", aliceCat.Id);

        // Bob no ve los movimientos de Alice
        var bobList = await bob.GetFromJsonAsync<PagedResponse<TransactionResponse>>("/api/transactions", TestHelpers.Json);
        bobList!.TotalItems.Should().Be(0);

        // Bob no puede usar una categoria de Alice
        var res = await bob.PostAsJsonAsync("/api/transactions", new TransactionRequest(5, DateOnly.Parse("2026-11-02"), null, aliceCat.Id), TestHelpers.Json);
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // Bob no puede borrar un movimiento de Alice
        var del = await bob.DeleteAsync($"/api/transactions/{tx.Id}");
        del.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task UpdateAndDelete_Work()
    {
        var client = await _factory.AuthenticatedClientAsync();
        var cats = await client.CategoriesAsync();
        var tx = await AddAsync(client, 100, "2026-11-03", cats.First(c => c.Type == CategoryType.Expense).Id, "Original");

        var upd = await client.PutAsJsonAsync($"/api/transactions/{tx.Id}",
            new TransactionRequest(150, DateOnly.Parse("2026-11-04"), "Editado", tx.CategoryId));
        upd.StatusCode.Should().Be(HttpStatusCode.OK);
        (await upd.Content.ReadFromJsonAsync<TransactionResponse>(TestHelpers.Json))!.Amount.Should().Be(150);

        (await client.DeleteAsync($"/api/transactions/{tx.Id}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await client.DeleteAsync($"/api/transactions/{tx.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeleteCategoryWithTransactions_Returns409()
    {
        var client = await _factory.AuthenticatedClientAsync();
        var cat = (await client.CategoriesAsync()).First();
        await AddAsync(client, 20, "2026-11-01", cat.Id);

        var res = await client.DeleteAsync($"/api/categories/{cat.Id}");

        res.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }
}
