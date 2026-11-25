using ClosedXML.Excel;

namespace WMS.Infrastructure.Services;

internal static class ExcelExportBuilder
{
    public static byte[] Create(
        string worksheetName,
        IReadOnlyList<string> headers,
        IEnumerable<IReadOnlyList<object?>> rows,
        IReadOnlyCollection<int>? dateColumns = null,
        IReadOnlyCollection<int>? moneyColumns = null,
        IReadOnlyCollection<int>? rateColumns = null)
    {
        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add(worksheetName);

        for (var index = 0; index < headers.Count; index++)
            worksheet.Cell(1, index + 1).Value = headers[index];

        var header = worksheet.Range(1, 1, 1, headers.Count);
        header.Style.Font.Bold = true;
        header.Style.Fill.BackgroundColor = XLColor.LightGray;
        worksheet.SheetView.FreezeRows(1);

        var rowNumber = 2;
        foreach (var row in rows)
        {
            for (var column = 0; column < headers.Count; column++)
                SetValue(worksheet.Cell(rowNumber, column + 1), row[column]);

            rowNumber++;
        }

        if (dateColumns != null)
        {
            foreach (var column in dateColumns)
                worksheet.Column(column).Style.DateFormat.Format = "yyyy-mm-dd hh:mm";
        }

        if (moneyColumns != null)
        {
            foreach (var column in moneyColumns)
                worksheet.Column(column).Style.NumberFormat.Format = "#,##0.00";
        }

        if (rateColumns != null)
        {
            foreach (var column in rateColumns)
                worksheet.Column(column).Style.NumberFormat.Format = "#,##0.000000";
        }

        worksheet.Columns().AdjustToContents();
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static void SetValue(IXLCell cell, object? value)
    {
        switch (value)
        {
            case null:
                break;
            case string text:
                cell.Value = text;
                break;
            case Guid id:
                cell.Value = id.ToString();
                break;
            case DateTime date:
                cell.Value = date;
                break;
            case bool flag:
                cell.Value = flag ? "Yes" : "No";
                break;
            case decimal number:
                cell.Value = number;
                break;
            case int number:
                cell.Value = number;
                break;
            case long number:
                cell.Value = number;
                break;
            default:
                cell.Value = value.ToString();
                break;
        }
    }
}
