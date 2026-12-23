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

    private static Task<PagedResponse<TransactionResponse>?> ListAsync(HttpClient client, string query) =>
        client.GetFromJsonAsync<PagedResponse<TransactionResponse>>($"/api/transactions{query}", TestHelpers.Json);

    [Fact]
    public async Task CreateAndList_FiltersByMonth()
    {
        var client = await _factory.AuthenticatedClientAsync();
        var cats = await client.CategoriesAsync();
        var salario = cats.Single(c => c.Name == "Salario");
        var comida = cats.Single(c => c.Name == "Alimentacion");

        await client.AddTransactionAsync(3000, "2026-11-01", salario.Id, "Sueldo");
        await client.AddTransactionAsync(120.50m, "2026-11-05", comida.Id, "Mercado");
        await client.AddTransactionAsync(80, "2026-10-28", comida.Id, "Mes pasado");

        var page = await ListAsync(client, "?month=2026-11");

        page!.TotalItems.Should().Be(2);
        page.Items.Should().BeInDescendingOrder(t => t.Date);
        page.Items.Should().OnlyContain(t => t.Date.Month == 11);
        page.Items.First(t => t.Description == "Mercado").Type.Should().Be(CategoryType.Expense);
    }

    [Fact]
    public async Task List_FiltersByTypeAndCategory()
    {
        var client = await _factory.AuthenticatedClientAsync();
        var cats = await client.CategoriesAsync();
        var salario = cats.Single(c => c.Name == "Salario");
        var comida = cats.Single(c => c.Name == "Alimentacion");
        var salud = cats.Single(c => c.Name == "Salud");
        await client.AddTransactionAsync(1000, "2026-11-01", salario.Id);
        await client.AddTransactionAsync(30, "2026-11-02", comida.Id);
        await client.AddTransactionAsync(60, "2026-11-03", salud.Id);

        (await ListAsync(client, "?type=Expense"))!.TotalItems.Should().Be(2);
        (await ListAsync(client, "?type=Income"))!.Items.Should().ContainSingle().Which.Amount.Should().Be(1000);
        (await ListAsync(client, $"?categoryId={salud.Id}"))!.Items.Should().ContainSingle().Which.Amount.Should().Be(60);
    }

    [Fact]
    public async Task List_SearchesDescriptionIgnoringCase_AndEscapesWildcards()
    {
        var client = await _factory.AuthenticatedClientAsync();
        var comida = (await client.CategoriesAsync()).Single(c => c.Name == "Alimentacion");
        await client.AddTransactionAsync(10, "2026-11-01", comida.Id, "Almuerzo en el MERCADO");
        await client.AddTransactionAsync(20, "2026-11-02", comida.Id, "Panaderia");
        await client.AddTransactionAsync(30, "2026-11-03", comida.Id, "Descuento 50% cena");

        (await ListAsync(client, "?search=mercado"))!.Items.Should().ContainSingle().Which.Amount.Should().Be(10);
        (await ListAsync(client, "?search=50%25"))!.Items.Should().ContainSingle().Which.Amount.Should().Be(30);
        // "%" solo no debe actuar como comodin y traer todo
        (await ListAsync(client, "?search=%25"))!.TotalItems.Should().Be(1);
    }

    [Fact]
    public async Task List_PaginatesAndClampsPageSize()
    {
        var client = await _factory.AuthenticatedClientAsync();
        var cat = (await client.CategoriesAsync())[0];
        for (var day = 1; day <= 5; day++)
            await client.AddTransactionAsync(day, $"2026-11-0{day}", cat.Id);

        var second = await ListAsync(client, "?pageSize=2&page=2");
        second!.TotalItems.Should().Be(5);
        second.TotalPages.Should().Be(3);
        second.Items.Select(t => t.Amount).Should().Equal(3m, 2m);

        var clamped = await ListAsync(client, "?pageSize=5000");
        clamped!.PageSize.Should().Be(100);
    }

    [Fact]
    public async Task Create_InvalidAmount_Returns400WithUniformErrorBody()
    {
        var client = await _factory.AuthenticatedClientAsync();
        var cat = (await client.CategoriesAsync())[0];

        var res = await client.PostAsJsonAsync("/api/transactions", new { amount = 0, date = "2026-11-01", categoryId = cat.Id });

        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var error = await res.ReadErrorAsync();
        error.Status.Should().Be(400);
        error.Message.Should().Contain("monto");
        error.Errors.Should().ContainKey("amount");
    }

    [Fact]
    public async Task Create_BlankDescription_IsStoredAsNull()
    {
        var client = await _factory.AuthenticatedClientAsync();
        var cat = (await client.CategoriesAsync())[0];

        var tx = await client.AddTransactionAsync(5, "2026-11-01", cat.Id, "   ");

        tx.Description.Should().BeNull();
    }

    [Fact]
    public async Task Summary_ComputesTotalsBalanceAndCategoryBreakdown()
    {
        var client = await _factory.AuthenticatedClientAsync();
        var cats = await client.CategoriesAsync();
        var salario = cats.Single(c => c.Name == "Salario");
        var comida = cats.Single(c => c.Name == "Alimentacion");
        var transporte = cats.Single(c => c.Name == "Transporte");

        await client.AddTransactionAsync(2500, "2026-09-01", salario.Id);
        await client.AddTransactionAsync(300, "2026-09-10", comida.Id);
        await client.AddTransactionAsync(200, "2026-09-11", comida.Id);
        await client.AddTransactionAsync(50, "2026-09-12", transporte.Id);
        await client.AddTransactionAsync(999, "2026-08-15", comida.Id); // otro mes: no entra en los totales

        var summary = await client.GetFromJsonAsync<SummaryResponse>("/api/summary?month=2026-09", TestHelpers.Json);

        summary!.TotalIncome.Should().Be(2500);
        summary.TotalExpense.Should().Be(550);
        summary.Balance.Should().Be(1950);
        summary.ByCategory.Should().HaveCount(3);
        summary.ByCategory[0].Name.Should().Be("Salario");
        summary.ByCategory.Single(c => c.Name == "Alimentacion").Total.Should().Be(500);
        summary.LastMonths.Should().HaveCount(6);
        summary.LastMonths[^1].Month.Should().Be("2026-09");
        summary.LastMonths[0].Month.Should().Be("2026-04");
        summary.LastMonths.Single(m => m.Month == "2026-08").Expense.Should().Be(999);
    }

    [Fact]
    public async Task Summary_KeepsDecimalPrecision()
    {
        var client = await _factory.AuthenticatedClientAsync();
        var comida = (await client.CategoriesAsync()).Single(c => c.Name == "Alimentacion");
        await client.AddTransactionAsync(0.10m, "2026-07-01", comida.Id);
        await client.AddTransactionAsync(0.20m, "2026-07-02", comida.Id);

        var summary = await client.GetFromJsonAsync<SummaryResponse>("/api/summary?month=2026-07", TestHelpers.Json);

        summary!.TotalExpense.Should().Be(0.30m);
    }

    [Fact]
    public async Task Summary_InvalidMonth_Returns400()
    {
        var client = await _factory.AuthenticatedClientAsync();

        var res = await client.GetAsync("/api/summary?month=noviembre");

        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.ReadErrorAsync()).Message.Should().Contain("yyyy-MM");
    }

    [Fact]
    public async Task UsersCannotSeeOrUseEachOthersData()
    {
        var alice = await _factory.AuthenticatedClientAsync();
        var bob = await _factory.AuthenticatedClientAsync();
        var aliceCat = (await alice.CategoriesAsync())[0];
        var tx = await alice.AddTransactionAsync(10, "2026-11-02", aliceCat.Id);

        // Bob no ve los movimientos de Alice
        (await ListAsync(bob, ""))!.TotalItems.Should().Be(0);

        // Bob no puede usar una categoria de Alice
        var res = await bob.PostAsJsonAsync("/api/transactions", new TransactionRequest(5, new DateOnly(2026, 11, 2), null, aliceCat.Id), TestHelpers.Json);
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // Bob no puede editar ni borrar un movimiento de Alice
        var upd = await bob.PutAsJsonAsync($"/api/transactions/{tx.Id}", new TransactionRequest(1, new DateOnly(2026, 11, 2), null, aliceCat.Id), TestHelpers.Json);
        upd.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await bob.DeleteAsync($"/api/transactions/{tx.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task UpdateAndDelete_Work()
    {
        var client = await _factory.AuthenticatedClientAsync();
        var cats = await client.CategoriesAsync();
        var tx = await client.AddTransactionAsync(100, "2026-11-03", cats.First(c => c.Type == CategoryType.Expense).Id, "Original");

        var upd = await client.PutAsJsonAsync($"/api/transactions/{tx.Id}",
            new TransactionRequest(150, new DateOnly(2026, 11, 4), "Editado", tx.CategoryId), TestHelpers.Json);
        upd.StatusCode.Should().Be(HttpStatusCode.OK);
        (await upd.Content.ReadFromJsonAsync<TransactionResponse>(TestHelpers.Json))!.Amount.Should().Be(150);

        (await client.DeleteAsync($"/api/transactions/{tx.Id}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await client.DeleteAsync($"/api/transactions/{tx.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
