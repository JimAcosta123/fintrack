using System.Net;
using System.Text;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using FinTrack.Api.Controllers;
using FinTrack.Api.DTOs;
using FinTrack.Api.Models;
using FinTrack.Api.Services;
using FluentAssertions;

namespace FinTrack.Tests;

/// <summary>Reglas del generador de archivos (sin base de datos).</summary>
public class TransactionExporterTests
{
    private static TransactionResponse Tx(decimal amount, string date, string? desc, string category = "Alimentación", CategoryType type = CategoryType.Expense) =>
        new(1, amount, DateOnly.Parse(date), desc, 1, category, type);

    [Theory]
    [InlineData("=1+1", "'=1+1")]
    [InlineData("+51 999", "'+51 999")]
    [InlineData("-5 de descuento", "'-5 de descuento")]
    [InlineData("@SUMA(A1)", "'@SUMA(A1)")]
    [InlineData("\tTabulado", "'\tTabulado")]
    [InlineData("Mercado = barato", "Mercado = barato")]   // solo importa el primer caracter
    public void NeutralizeFormula_PrefixesDangerousStarts(string input, string expected) =>
        TransactionExporter.NeutralizeFormula(input).Should().Be(expected);

    [Theory]
    [InlineData("Simple", "Simple")]
    [InlineData("Con, coma", "Con, coma")]   // con ";" como separador, la coma ya no requiere comillas
    [InlineData("Cena; propina", "\"Cena; propina\"")]
    [InlineData("Dice \"hola\"", "\"Dice \"\"hola\"\"\"")]
    [InlineData("Dos\nlineas", "\"Dos\nlineas\"")]
    [InlineData("=HYPERLINK(\"x\",\"y\")", "\"'=HYPERLINK(\"\"x\"\",\"\"y\"\")\"")]
    [InlineData(null, "")]
    public void EscapeCsv_FollowsRfc4180(string? input, string expected) =>
        TransactionExporter.EscapeCsv(input).Should().Be(expected);

    [Fact]
    public void ToCsv_StartsWithUtf8Bom_AndKeepsAccents()
    {
        var bytes = TransactionExporter.ToCsv([Tx(1234.5m, "2026-12-05", "Piña y ñoquis")]);

        bytes.Take(3).Should().Equal(0xEF, 0xBB, 0xBF);
        var text = Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        text.Should().Be(
            "Fecha;Tipo;Categoría;Descripción;Monto\r\n" +
            "2026-12-05;Gasto;Alimentación;Piña y ñoquis;1234.50\r\n");
    }

    /// <summary>
    /// Simula como Excel en Windows es-PE abre el CSV con doble clic: separador de listas ";" y
    /// decimal "." (los valores de Get-Culture en es-PE). Cada fila debe dar 5 columnas y el monto un numero.
    /// </summary>
    [Fact]
    public void ToCsv_SplitsIntoFiveColumns_AndAmountsParseAsNumbersInPeruLocale()
    {
        var peru = System.Globalization.CultureInfo.GetCultureInfo("es-PE");
        peru.TextInfo.ListSeparator.Should().Be(TransactionExporter.CsvSeparator.ToString());

        var bytes = TransactionExporter.ToCsv([
            Tx(1234.5m, "2026-12-05", "Cena; propina, \"servicio\" incluido"),
            Tx(1000000m, "2026-12-06", "Linea 1\nLinea 2"),
            Tx(0.05m, "2026-12-07", null),
        ]);
        var records = CsvParser.Parse(Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3), TransactionExporter.CsvSeparator);

        records.Should().HaveCount(4).And.OnlyContain(r => r.Length == 5);
        records[1][3].Should().Be("Cena; propina, \"servicio\" incluido");
        records[2][3].Should().Be("Linea 1\nLinea 2");
        records.Skip(1).Select(r => decimal.Parse(r[4], System.Globalization.NumberStyles.Number, peru))
            .Should().Equal(1234.5m, 1000000m, 0.05m);
        records.Skip(1).Should().OnlyContain(r => !r[4].Contains(','));   // sin separador de miles
    }

    [Fact]
    public void ToXlsx_WritesTypedCells_AndTextNeverBecomesFormula()
    {
        var bytes = TransactionExporter.ToXlsx([
            Tx(3000m, "2026-12-01", "Sueldo", "Salario", CategoryType.Income),
            Tx(45.9m, "2026-12-02", "=CMD()"),
        ]);

        var rows = XlsxReader.Rows(bytes);
        rows[0].Should().Equal("Fecha", "Tipo", "Categoría", "Descripción", "Monto");
        rows[1].Should().Equal(new DateTime(2026, 12, 1).ToOADate().ToString(System.Globalization.CultureInfo.InvariantCulture), "Ingreso", "Salario", "Sueldo", "3000");
        rows[2][3].Should().Be("=CMD()");   // se guarda como texto literal
        XlsxReader.FormulaCount(bytes).Should().Be(0);
    }

    [Theory]
    [InlineData("2026-12", CategoryType.Expense, "csv", "fintrack-movimientos-2026-12-gastos.csv")]
    [InlineData(null, CategoryType.Income, "xlsx", "fintrack-movimientos-todos-ingresos.xlsx")]
    [InlineData("2026-01", null, "csv", "fintrack-movimientos-2026-01.csv")]
    public void ExportFileName_DescribesFilters(string? month, CategoryType? type, string ext, string expected) =>
        TransactionsController.ExportFileName(month, type, ext).Should().Be(expected);
}

public class ExportEndpointTests : IClassFixture<FinTrackApiFactory>
{
    private readonly FinTrackApiFactory _factory;

    public ExportEndpointTests(FinTrackApiFactory factory) => _factory = factory;

    /// <summary>Usuario con 3 movimientos en dic-2026 (2 gastos, 1 ingreso) y 1 en nov-2026.</summary>
    private async Task<HttpClient> SeededClientAsync()
    {
        var client = await _factory.AuthenticatedClientAsync();
        var cats = await client.CategoriesAsync();
        var salario = cats.Single(c => c.Name == "Salario").Id;
        var comida = cats.Single(c => c.Name == "Alimentacion").Id;
        await client.AddTransactionAsync(3000, "2026-12-01", salario, "Sueldo diciembre");
        await client.AddTransactionAsync(85.5m, "2026-12-03", comida, "Panadería; café y piña");
        await client.AddTransactionAsync(20, "2026-12-10", comida, "=HYPERLINK(\"http://malo\")");
        await client.AddTransactionAsync(999, "2026-11-28", comida, "Mes anterior");
        return client;
    }

    private static async Task<string[]> CsvLinesAsync(HttpResponseMessage res)
    {
        var bytes = await res.Content.ReadAsByteArrayAsync();
        bytes.Take(3).Should().Equal(0xEF, 0xBB, 0xBF);
        return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
    }

    [Fact]
    public async Task Csv_RespectsMonthAndType_AndExportsEverything()
    {
        var client = await SeededClientAsync();

        var res = await client.GetAsync("/api/transactions/export?format=csv&month=2026-12&type=Expense");

        res.StatusCode.Should().Be(HttpStatusCode.OK);
        res.Content.Headers.ContentType!.MediaType.Should().Be("text/csv");
        res.Content.Headers.ContentDisposition!.FileName.Should().Be("fintrack-movimientos-2026-12-gastos.csv");
        res.Headers.CacheControl!.NoStore.Should().BeTrue();

        var lines = await CsvLinesAsync(res);
        lines.Should().Equal(
            "Fecha;Tipo;Categoría;Descripción;Monto",
            "2026-12-03;Gasto;Alimentacion;\"Panadería; café y piña\";85.50",
            "2026-12-10;Gasto;Alimentacion;\"'=HYPERLINK(\"\"http://malo\"\")\";20.00");
    }

    [Fact]
    public async Task Csv_WithoutFilters_ExportsAllRowsBeyondOnePage()
    {
        var client = await _factory.AuthenticatedClientAsync();
        var cat = (await client.CategoriesAsync())[0].Id;
        for (var i = 1; i <= 25; i++)   // mas que el tamano de pagina por defecto (20)
            await client.AddTransactionAsync(i, $"2026-10-{i:00}", cat);

        var lines = await CsvLinesAsync(await client.GetAsync("/api/transactions/export?format=csv"));

        lines.Should().HaveCount(26);   // encabezado + 25
        lines[1].Should().StartWith("2026-10-01");   // del mas antiguo al mas reciente
    }

    [Fact]
    public async Task Xlsx_ReturnsValidWorkbookWithSameRows()
    {
        var client = await SeededClientAsync();

        var res = await client.GetAsync("/api/transactions/export?format=xlsx&month=2026-12");

        res.StatusCode.Should().Be(HttpStatusCode.OK);
        res.Content.Headers.ContentType!.MediaType.Should().Be("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        res.Content.Headers.ContentDisposition!.FileName.Should().Be("fintrack-movimientos-2026-12.xlsx");

        var bytes = await res.Content.ReadAsByteArrayAsync();
        var rows = XlsxReader.Rows(bytes);
        rows.Should().HaveCount(4);
        rows.Skip(1).Select(r => r[3]).Should().Equal("Sueldo diciembre", "Panadería; café y piña", "=HYPERLINK(\"http://malo\")");
        rows[1][1].Should().Be("Ingreso");
        XlsxReader.FormulaCount(bytes).Should().Be(0);
    }

    [Fact]
    public async Task Export_OnlyIncludesOwnTransactions()
    {
        var alice = await SeededClientAsync();
        var bob = await _factory.AuthenticatedClientAsync();
        var bobCat = (await bob.CategoriesAsync())[0].Id;
        await bob.AddTransactionAsync(7, "2026-12-15", bobCat, "Solo de Bob");

        var bobLines = await CsvLinesAsync(await bob.GetAsync("/api/transactions/export?format=csv&month=2026-12"));
        var aliceLines = await CsvLinesAsync(await alice.GetAsync("/api/transactions/export?format=csv&month=2026-12"));

        bobLines.Should().HaveCount(2).And.Contain(l => l.Contains("Solo de Bob"));
        aliceLines.Should().HaveCount(4).And.NotContain(l => l.Contains("Solo de Bob"));
    }

    [Fact]
    public async Task Export_WithoutToken_Returns401()
    {
        var res = await _factory.CreateClient().GetAsync("/api/transactions/export?format=csv");

        res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("format=pdf", "csv o xlsx")]
    [InlineData("format=", "csv o xlsx")]
    [InlineData("format=csv&month=diciembre", "yyyy-MM")]
    public async Task Export_InvalidParameters_Returns400(string query, string messagePart)
    {
        var client = await _factory.AuthenticatedClientAsync();

        var res = await client.GetAsync($"/api/transactions/export?{query}");

        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await res.ReadErrorAsync()).Message.Should().Contain(messagePart);
    }
}

/// <summary>Lector CSV minimo (RFC 4180) para las pruebas: respeta comillas, comillas dobles y saltos de linea.</summary>
internal static class CsvParser
{
    public static List<string[]> Parse(string text, char separator)
    {
        var records = new List<string[]>();
        var fields = new List<string>();
        var field = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];
            if (quoted)
            {
                if (ch == '"' && i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
                else if (ch == '"') quoted = false;
                else field.Append(ch);
            }
            else if (ch == '"') quoted = true;
            else if (ch == separator) { fields.Add(field.ToString()); field.Clear(); }
            else if (ch == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
            {
                fields.Add(field.ToString()); field.Clear();
                records.Add([.. fields]); fields.Clear();
                i++;
            }
            else field.Append(ch);
        }
        return records;
    }
}

/// <summary>Lector minimo de .xlsx para las pruebas (valores de celda como texto).</summary>
internal static class XlsxReader
{
    public static List<string[]> Rows(byte[] bytes)
    {
        using var doc = SpreadsheetDocument.Open(new MemoryStream(bytes), isEditable: false);
        var sheet = doc.WorkbookPart!.WorksheetParts.Single().Worksheet!;
        return sheet.Descendants<Row>()
            .Select(r => r.Elements<Cell>().Select(c => c.InlineString?.Text?.Text ?? c.CellValue?.Text ?? string.Empty).ToArray())
            .ToList();
    }

    public static int FormulaCount(byte[] bytes)
    {
        using var doc = SpreadsheetDocument.Open(new MemoryStream(bytes), isEditable: false);
        return doc.WorkbookPart!.WorksheetParts.Single().Worksheet!.Descendants<CellFormula>().Count();
    }
}
