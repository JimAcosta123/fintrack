using System.Globalization;
using System.Text;
using System.Xml;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using FinTrack.Api.DTOs;
using FinTrack.Api.Models;

namespace FinTrack.Api.Services;

/// <summary>
/// Genera los archivos de exportacion (CSV y Excel) a partir de movimientos ya filtrados.
/// Es una clase pura, sin base de datos, para poder probarla de forma aislada.
/// </summary>
public static class TransactionExporter
{
    public static readonly string[] Headers = ["Fecha", "Tipo", "Categoría", "Descripción", "Monto"];

    /// <summary>Marca de orden de bytes UTF-8: sin ella Excel abre el CSV como ANSI y rompe tildes y ñ.</summary>
    private static readonly byte[] Utf8Bom = [0xEF, 0xBB, 0xBF];

    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    public static string TypeLabel(CategoryType type) => type == CategoryType.Income ? "Ingreso" : "Gasto";

    // ---------------------------------------------------------------- CSV

    /// <summary>
    /// Separador de campos. Excel usa el "separador de listas" de Windows al abrir un CSV con doble clic,
    /// y en Windows configurado para Peru (es-PE) ese separador es ";" (no ","). No se usa la linea
    /// "sep=;" porque hace que Excel ignore el BOM y rompa las tildes.
    /// </summary>
    public const char CsvSeparator = ';';

    /// <summary>
    /// CSV con BOM UTF-8, separador punto y coma, fin de linea CRLF y montos con punto decimal y sin
    /// separador de miles (en es-PE el decimal es "."; asi Excel los reconoce como numeros).
    /// </summary>
    public static byte[] ToCsv(IEnumerable<TransactionResponse> rows)
    {
        var sb = new StringBuilder();
        sb.Append(string.Join(CsvSeparator, Headers.Select(EscapeCsv))).Append("\r\n");
        foreach (var t in rows)
        {
            sb.Append(t.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append(CsvSeparator)
              .Append(EscapeCsv(TypeLabel(t.Type))).Append(CsvSeparator)
              .Append(EscapeCsv(t.CategoryName)).Append(CsvSeparator)
              .Append(EscapeCsv(t.Description)).Append(CsvSeparator)
              .Append(t.Amount.ToString("0.00", CultureInfo.InvariantCulture))
              .Append("\r\n");
        }

        var body = Utf8NoBom.GetBytes(sb.ToString());
        var result = new byte[Utf8Bom.Length + body.Length];
        Utf8Bom.CopyTo(result, 0);
        body.CopyTo(result, Utf8Bom.Length);
        return result;
    }

    /// <summary>
    /// Escapa un campo de texto para CSV (RFC 4180, con ";" como separador) y neutraliza la inyeccion
    /// de formulas: un valor que empieza con = + - @ (o tabulador / retorno) se antepone con un apostrofo,
    /// asi Excel lo muestra como texto en vez de ejecutarlo. Se pone entre comillas si contiene
    /// punto y coma, comillas o saltos de linea (las comas ya no necesitan comillas).
    /// </summary>
    public static string EscapeCsv(string? value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        var v = NeutralizeFormula(value);
        return v.AsSpan().IndexOfAny(";\"\r\n") >= 0 ? "\"" + v.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"" : v;
    }

    public static string NeutralizeFormula(string value) =>
        value.Length > 0 && "=+-@\t\r".Contains(value[0], StringComparison.Ordinal) ? "'" + value : value;

    // ---------------------------------------------------------------- Excel

    private const uint StyleHeader = 1;
    private const uint StyleDate = 2;
    private const uint StyleAmount = 3;

    /// <summary>
    /// Libro .xlsx con una hoja "Movimientos": encabezado en negrita fijo, autofiltro,
    /// fechas como fechas reales y montos como numeros (se pueden sumar y ordenar en Excel).
    /// Los textos se guardan como cadenas, nunca como formulas.
    /// </summary>
    public static byte[] ToXlsx(IReadOnlyList<TransactionResponse> rows)
    {
        using var stream = new MemoryStream();
        using (var doc = SpreadsheetDocument.Create(stream, SpreadsheetDocumentType.Workbook))
        {
            var workbookPart = doc.AddWorkbookPart();
            workbookPart.Workbook = new Workbook();

            var stylesPart = workbookPart.AddNewPart<WorkbookStylesPart>();
            stylesPart.Stylesheet = BuildStylesheet();

            var sheetPart = workbookPart.AddNewPart<WorksheetPart>();
            var sheetData = new SheetData();
            var lastRow = (uint)rows.Count + 1;

            var header = new Row { RowIndex = 1 };
            for (var c = 0; c < Headers.Length; c++)
                header.Append(TextCell(Ref(c, 1), Headers[c], StyleHeader));
            sheetData.Append(header);

            uint r = 2;
            foreach (var t in rows)
            {
                var row = new Row { RowIndex = r };
                row.Append(
                    NumberCell(Ref(0, r), t.Date.ToDateTime(TimeOnly.MinValue).ToOADate().ToString(CultureInfo.InvariantCulture), StyleDate),
                    TextCell(Ref(1, r), TypeLabel(t.Type)),
                    TextCell(Ref(2, r), t.CategoryName),
                    TextCell(Ref(3, r), t.Description ?? string.Empty),
                    NumberCell(Ref(4, r), t.Amount.ToString(CultureInfo.InvariantCulture), StyleAmount));
                sheetData.Append(row);
                r++;
            }

            sheetPart.Worksheet = new Worksheet(
                new SheetViews(new SheetView(
                    new Pane { VerticalSplit = 1, TopLeftCell = "A2", ActivePane = PaneValues.BottomLeft, State = PaneStateValues.Frozen })
                { WorkbookViewId = 0 }),
                new Columns(
                    new Column { Min = 1, Max = 1, Width = 12, CustomWidth = true },
                    new Column { Min = 2, Max = 2, Width = 10, CustomWidth = true },
                    new Column { Min = 3, Max = 3, Width = 22, CustomWidth = true },
                    new Column { Min = 4, Max = 4, Width = 45, CustomWidth = true },
                    new Column { Min = 5, Max = 5, Width = 14, CustomWidth = true }),
                sheetData,
                new AutoFilter { Reference = $"A1:E{lastRow}" });

            workbookPart.Workbook.Append(new Sheets(
                new Sheet { Id = workbookPart.GetIdOfPart(sheetPart), SheetId = 1, Name = "Movimientos" }));
        }
        return stream.ToArray();
    }

    private static string Ref(int column, uint row) => $"{(char)('A' + column)}{row}";

    private static Cell TextCell(string reference, string value, uint style = 0) => new()
    {
        CellReference = reference,
        DataType = CellValues.InlineString,
        StyleIndex = style == 0 ? null : style,
        InlineString = new InlineString(new Text(CleanXml(value)) { Space = SpaceProcessingModeValues.Preserve }),
    };

    private static Cell NumberCell(string reference, string value, uint style) => new()
    {
        CellReference = reference,
        DataType = CellValues.Number,
        StyleIndex = style,
        CellValue = new CellValue(value),
    };

    /// <summary>Quita caracteres de control que XML no admite (romperian el archivo).</summary>
    private static string CleanXml(string value) =>
        value.All(XmlConvert.IsXmlChar) ? value : new string(value.Where(XmlConvert.IsXmlChar).ToArray());

    private static Stylesheet BuildStylesheet() => new(
        new NumberingFormats(new NumberingFormat { NumberFormatId = 164, FormatCode = "dd/mm/yyyy" }) { Count = 1 },
        new Fonts(
            new Font(),
            new Font(new Bold())) { Count = 2 },
        // Excel exige estos dos rellenos por defecto
        new Fills(
            new Fill(new PatternFill { PatternType = PatternValues.None }),
            new Fill(new PatternFill { PatternType = PatternValues.Gray125 })) { Count = 2 },
        new Borders(new Border()) { Count = 1 },
        new CellFormats(
            new CellFormat(),                                                             // 0: normal
            new CellFormat { FontId = 1, ApplyFont = true },                              // 1: encabezado
            new CellFormat { NumberFormatId = 164, ApplyNumberFormat = true },            // 2: fecha
            new CellFormat { NumberFormatId = 4, ApplyNumberFormat = true }) { Count = 4 }); // 3: #,##0.00
}
