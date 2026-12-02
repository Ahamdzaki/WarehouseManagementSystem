using ClosedXML.Excel;
using WMS.Infrastructure.Pdf;

namespace WMS.Infrastructure.Excel;

public enum ExcelKind
{
    /// <summary>Free text, such as names and notes.</summary>
    Text,
    /// <summary>Text kept exactly, such as phone and invoice numbers.</summary>
    Code,
    /// <summary>A status, currency, unit or method shown in Dari.</summary>
    Term,
    /// <summary>A whole number, such as a count.</summary>
    Count,
    /// <summary>A quantity or rate, shown with only the decimals it has.</summary>
    Number,
    /// <summary>An amount in dollars.</summary>
    Usd,
    /// <summary>An amount in afghani.</summary>
    Afn,
    /// <summary>An amount in the currency given by the column's Currency.</summary>
    Money,
    /// <summary>A business date, which carries no time zone.</summary>
    Date,
    /// <summary>A UTC timestamp, shown in Kabul time.</summary>
    Timestamp
}

public sealed record ExcelColumn<T>(
    string Header,
    Func<T, object?> Value,
    ExcelKind Kind = ExcelKind.Text,
    Func<T, string?>? Currency = null);

// The one way every Excel export is built: Dari, right-to-left, with real
// numbers that can be summed and Shamsi dates kept as text.
public static class PersianExcel
{
    private const string FontName = "Tahoma";
    private const int MaxSheetName = 31;
    private const double MinWidth = 10;
    private const double MaxWidth = 50;
    private const int TitleRow = 1;
    private const int HeaderRow = 2;

    private static readonly XLColor HeaderFill = XLColor.FromHtml("#3641F5");
    private static readonly TimeSpan KabulOffset = new(4, 30, 0);

    public static byte[] Create<T>(
        string sheetName,
        IReadOnlyList<ExcelColumn<T>> columns,
        IEnumerable<T> rows)
    {
        using var workbook = new XLWorkbook();
        workbook.Style.Font.FontName = FontName;
        workbook.Style.Font.FontSize = 11;

        var sheet = workbook.Worksheets.Add(SafeSheetName(sheetName));
        sheet.RightToLeft = true;

        var title = sheet.Range(TitleRow, 1, TitleRow, columns.Count).Merge();
        title.Value =
            $"{PdfLabels.CompanyName} - {sheetName} - {PdfLabels.PrintedAt}: " +
            PersianFormat.ShamsiDateTime(PersianFormat.KabulNow());
        title.Style.Font.Bold = true;
        title.Style.Font.FontSize = 13;

        for (var index = 0; index < columns.Count; index++)
            sheet.Cell(HeaderRow, index + 1).Value = columns[index].Header;

        var header = sheet.Range(HeaderRow, 1, HeaderRow, columns.Count);
        header.Style.Font.Bold = true;
        header.Style.Font.FontColor = XLColor.White;
        header.Style.Fill.BackgroundColor = HeaderFill;
        header.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

        var rowNumber = HeaderRow;
        foreach (var row in rows)
        {
            rowNumber++;
            for (var index = 0; index < columns.Count; index++)
                Write(sheet.Cell(rowNumber, index + 1), columns[index], row);
        }

        sheet.Range(HeaderRow, 1, rowNumber, columns.Count).SetAutoFilter();
        sheet.SheetView.FreezeRows(HeaderRow);

        // The merged title would make every column as wide as itself.
        sheet.Columns(1, columns.Count).AdjustToContents(HeaderRow, rowNumber);
        foreach (var column in sheet.Columns(1, columns.Count))
            column.Width = Math.Clamp(column.Width + 2, MinWidth, MaxWidth);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static void Write<T>(IXLCell cell, ExcelColumn<T> column, T row)
    {
        var value = column.Value(row);
        if (value is null || value is string { Length: 0 })
            return;

        switch (column.Kind)
        {
            case ExcelKind.Term:
                SetText(cell, PdfLabels.Translate(Convert.ToString(value)));
                break;
            case ExcelKind.Count:
                cell.Value = Convert.ToDecimal(value);
                cell.Style.NumberFormat.Format = "#,##0";
                break;
            case ExcelKind.Number:
                // General keeps 2.5 as 2.5 and 70 as 70, without a stray point.
                cell.Value = Convert.ToDecimal(value);
                break;
            case ExcelKind.Usd:
            case ExcelKind.Afn:
            case ExcelKind.Money:
                cell.Value = Convert.ToDecimal(value);
                cell.Style.NumberFormat.Format =
                    IsAfn(column, row) ? "#,##0" : "#,##0.00";
                break;
            case ExcelKind.Date:
                SetText(cell, PersianFormat.ShamsiDate((DateTime)value));
                break;
            case ExcelKind.Timestamp:
                SetText(cell, PersianFormat.ShamsiDateTime(
                    DateTime.SpecifyKind((DateTime)value, DateTimeKind.Unspecified) +
                    KabulOffset));
                break;
            default:
                SetText(cell, Convert.ToString(value) ?? string.Empty);
                break;
        }
    }

    private static bool IsAfn<T>(ExcelColumn<T> column, T row) =>
        column.Kind == ExcelKind.Afn ||
        (column.Kind == ExcelKind.Money &&
         string.Equals(column.Currency?.Invoke(row)?.Trim(), "AFN",
             StringComparison.OrdinalIgnoreCase));

    // Text stays text, so leading zeros survive and Excel never reads a
    // value such as "=1+1" or "+93…" as a formula.
    private static void SetText(IXLCell cell, string text)
    {
        cell.Value = text;
        if (text.Length > 0 && text[0] is '=' or '+' or '-' or '@' or '\t' or '\r')
            cell.Style.IncludeQuotePrefix = true;
    }

    private static string SafeSheetName(string name)
    {
        var clean = new string(name
            .Where(character => character is not (':' or '\\' or '/' or '?' or '*' or '[' or ']'))
            .ToArray()).Trim('\'').Trim();
        return clean.Length <= MaxSheetName ? clean : clean[..MaxSheetName];
    }
}
