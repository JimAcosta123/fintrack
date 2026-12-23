using System.Net;
using System.Net.Http.Json;
using FinTrack.Api.DTOs;
using FinTrack.Api.Models;
using FinTrack.Api.Services;
using FluentAssertions;

namespace FinTrack.Tests;

/// <summary>Reglas de calculo del estado del presupuesto (sin base de datos).</summary>
public class BudgetEvaluateTests
{
    [Theory]
    [InlineData(0, 0, BudgetStatus.Ok)]
    [InlineData(79.9, 79.9, BudgetStatus.Ok)]
    [InlineData(80, 80, BudgetStatus.Warning)]
    [InlineData(100, 100, BudgetStatus.Warning)]   // justo en el limite: aun no se supera
    [InlineData(100.01, 100, BudgetStatus.Exceeded)]
    [InlineData(250, 250, BudgetStatus.Exceeded)]
    public void Evaluate_ComputesPercentAndStatus(double spent, double expectedPercent, BudgetStatus expected)
    {
        var result = BudgetService.Evaluate(1, "Comida", 100m, (decimal)spent);

        result.Status.Should().Be(expected);
        result.PercentUsed.Should().Be((decimal)expectedPercent);
        result.Remaining.Should().Be(100m - (decimal)spent);
    }

    [Fact]
    public void Evaluate_RoundsPercentToOneDecimal()
    {
        BudgetService.Evaluate(1, "Comida", 300m, 100m).PercentUsed.Should().Be(33.3m);
    }
}

public class BudgetsTests : IClassFixture<FinTrackApiFactory>
{
    private readonly FinTrackApiFactory _factory;

    public BudgetsTests(FinTrackApiFactory factory) => _factory = factory;

    private static async Task<HttpResponseMessage> SetBudgetAsync(HttpClient client, int categoryId, decimal amount) =>
        await client.PutAsJsonAsync($"/api/budgets/{categoryId}", new BudgetRequest(amount), TestHelpers.Json);

    private static async Task<BudgetOverviewResponse> OverviewAsync(HttpClient client, string month) =>
        (await client.GetFromJsonAsync<BudgetOverviewResponse>($"/api/budgets?month={month}", TestHelpers.Json))!;

    [Fact]
    public async Task Overview_ComparesSpentAgainstLimitPerMonth()
    {
        var client = await _factory.AuthenticatedClientAsync();
        var cats = await client.CategoriesAsync();
        var comida = cats.Single(c => c.Name == "Alimentacion");
        var transporte = cats.Single(c => c.Name == "Transporte");
        var salud = cats.Single(c => c.Name == "Salud");

        (await SetBudgetAsync(client, comida.Id, 500)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await SetBudgetAsync(client, transporte.Id, 100)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await SetBudgetAsync(client, salud.Id, 200)).StatusCode.Should().Be(HttpStatusCode.OK);

        await client.AddTransactionAsync(300, "2026-10-03", comida.Id);
        await client.AddTransactionAsync(150, "2026-10-20", comida.Id);   // 450 de 500 = 90% -> Warning
        await client.AddTransactionAsync(130, "2026-10-05", transporte.Id); // 130 de 100 -> Exceeded
        await client.AddTransactionAsync(999, "2026-09-30", salud.Id);      // otro mes: no cuenta

        var overview = await OverviewAsync(client, "2026-10");

        overview.Month.Should().Be("2026-10");
        overview.TotalBudgeted.Should().Be(800);
        overview.TotalSpent.Should().Be(580);
        overview.WarningCount.Should().Be(1);
        overview.ExceededCount.Should().Be(1);
        // Ordenado de mas a menos usado
        overview.Items.Select(i => i.CategoryName).Should().Equal("Transporte", "Alimentacion", "Salud");
        overview.Items[0].Status.Should().Be(BudgetStatus.Exceeded);
        overview.Items[0].Remaining.Should().Be(-30);
        overview.Items[1].PercentUsed.Should().Be(90);
        overview.Items[2].Spent.Should().Be(0);
        overview.Items[2].Status.Should().Be(BudgetStatus.Ok);

        // El mismo limite se aplica a otro mes con su propio gasto
        var september = await OverviewAsync(client, "2026-09");
        september.Items.Single(i => i.CategoryName == "Salud").Status.Should().Be(BudgetStatus.Exceeded);
    }

    [Fact]
    public async Task Set_TwiceUpdatesInsteadOfDuplicating_AndReportsCurrentMonth()
    {
        var client = await _factory.AuthenticatedClientAsync();
        var comida = (await client.CategoriesAsync()).Single(c => c.Name == "Alimentacion");
        var today = DateOnly.FromDateTime(DateTime.Now).ToString("yyyy-MM-dd");
        await client.AddTransactionAsync(60, today, comida.Id);

        await SetBudgetAsync(client, comida.Id, 100);
        var res = await SetBudgetAsync(client, comida.Id, 50);

        res.StatusCode.Should().Be(HttpStatusCode.OK);
        var budget = (await res.Content.ReadFromJsonAsync<BudgetResponse>(TestHelpers.Json))!;
        budget.Amount.Should().Be(50);
        budget.Spent.Should().Be(60);
        budget.Status.Should().Be(BudgetStatus.Exceeded);
        (await OverviewAsync(client, today[..7])).Items.Should().ContainSingle();
    }

    [Fact]
    public async Task Set_OnIncomeCategory_Returns400()
    {
        var client = await _factory.AuthenticatedClientAsync();
        var salario = (await client.CategoriesAsync()).Single(c => c.Name == "Salario");

        var res = await SetBudgetAsync(client, salario.Id, 1000);

        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.ReadErrorAsync()).Message.Should().Contain("gasto");
    }

    [Fact]
    public async Task Set_InvalidAmount_Returns400WithFieldError()
    {
        var client = await _factory.AuthenticatedClientAsync();
        var comida = (await client.CategoriesAsync()).Single(c => c.Name == "Alimentacion");

        var res = await SetBudgetAsync(client, comida.Id, 0);

        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.ReadErrorAsync()).Errors.Should().ContainKey("amount");
    }

    [Fact]
    public async Task Delete_RemovesBudget_ThenReturns404()
    {
        var client = await _factory.AuthenticatedClientAsync();
        var comida = (await client.CategoriesAsync()).Single(c => c.Name == "Alimentacion");
        await SetBudgetAsync(client, comida.Id, 100);

        (await client.DeleteAsync($"/api/budgets/{comida.Id}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await client.DeleteAsync($"/api/budgets/{comida.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await OverviewAsync(client, "2026-10")).Items.Should().BeEmpty();
    }

    [Fact]
    public async Task UsersCannotSeeOrTouchOthersBudgets()
    {
        var alice = await _factory.AuthenticatedClientAsync();
        var bob = await _factory.AuthenticatedClientAsync();
        var aliceFood = (await alice.CategoriesAsync()).Single(c => c.Name == "Alimentacion");
        await SetBudgetAsync(alice, aliceFood.Id, 100);

        (await OverviewAsync(bob, "2026-10")).Items.Should().BeEmpty();
        (await SetBudgetAsync(bob, aliceFood.Id, 1)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await bob.DeleteAsync($"/api/budgets/{aliceFood.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await OverviewAsync(alice, "2026-10")).Items.Should().ContainSingle().Which.Amount.Should().Be(100);
    }

    [Fact]
    public async Task DeletingCategory_AlsoDeletesItsBudget()
    {
        var client = await _factory.AuthenticatedClientAsync();
        var ocio = (await client.CategoriesAsync()).Single(c => c.Name == "Entretenimiento");
        await SetBudgetAsync(client, ocio.Id, 80);

        (await client.DeleteAsync($"/api/categories/{ocio.Id}")).StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await OverviewAsync(client, "2026-10")).Items.Should().BeEmpty();
    }

    [Fact]
    public async Task CategoryWithBudget_CannotBecomeIncome()
    {
        var client = await _factory.AuthenticatedClientAsync();
        var vivienda = (await client.CategoriesAsync()).Single(c => c.Name == "Vivienda");
        await SetBudgetAsync(client, vivienda.Id, 900);

        var res = await client.PutAsJsonAsync($"/api/categories/{vivienda.Id}", new CategoryRequest("Vivienda", CategoryType.Income), TestHelpers.Json);

        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.ReadErrorAsync()).Message.Should().Contain("presupuesto");
    }

    [Fact]
    public async Task Overview_InvalidMonth_Returns400()
    {
        var client = await _factory.AuthenticatedClientAsync();

        (await client.GetAsync("/api/budgets?month=2026-13")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
