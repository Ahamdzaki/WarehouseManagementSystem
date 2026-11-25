using System.Globalization;
using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;

namespace WMS.Infrastructure.Services;

internal sealed record InvoicePdfDocument(
    string InvoiceType,
    string InvoiceNumber,
    DateTime InvoiceDate,
    string CounterpartyLabel,
    string CounterpartyName,
    string? CounterpartyPhone,
    string? CounterpartyAddress,
    string CurrencyCode,
    decimal TotalAmount,
    decimal PaidAmount,
    decimal RemainingAmount,
    string Status,
    string PaymentStatus,
    decimal ExchangeRate,
    DateTime ExchangeRateDate,
    decimal TotalAmountUsd,
    decimal TotalAmountAfn,
    decimal PaidAmountUsd,
    decimal PaidAmountAfn,
    decimal RemainingAmountUsd,
    decimal RemainingAmountAfn,
    string? Notes,
    IReadOnlyList<InvoicePdfLine> Lines);

internal sealed record InvoicePdfLine(
    string ProductName,
    decimal Quantity,
    decimal UnitPrice,
    decimal TotalPrice);

internal static class InvoicePdfGenerator
{
    static InvoicePdfGenerator()
    {
        GlobalFontSettings.FontResolver = new WmsPdfFontResolver();
    }

    private const double Margin = 40;
    private const double PageWidth = 595.28;
    private const double PageHeight = 841.89;

    public static byte[] Create(InvoicePdfDocument invoice)
    {
        using var document = new PdfDocument();
        document.Info.Title = $"{invoice.InvoiceType} {invoice.InvoiceNumber}";
        document.Info.Creator = "Warehouse Management System";

        var pageNumber = 0;
        PdfPage page = null!;
        XGraphics graphics = null!;
        double y = 0;

        void NewPage(bool includePartyDetails, bool includeTableHeader = true)
        {
            graphics?.Dispose();
            pageNumber++;
            page = document.AddPage();
            page.Size = PdfSharp.PageSize.A4;
            graphics = XGraphics.FromPdfPage(page);
            DrawHeader(graphics, invoice, pageNumber);
            y = includePartyDetails
                ? DrawCounterparty(graphics, invoice)
                : 132;
            if (includeTableHeader)
                DrawTableHeader(graphics, ref y, invoice.CurrencyCode);
        }

        NewPage(includePartyDetails: true);

        foreach (var line in invoice.Lines)
        {
            if (y + 28 > PageHeight - Margin - 132)
                NewPage(includePartyDetails: false);

            DrawLine(graphics, line, invoice.CurrencyCode, ref y);
        }

        if (y + 168 > PageHeight - Margin)
            NewPage(includePartyDetails: false, includeTableHeader: false);

        DrawTotals(graphics, invoice, y);
        graphics.Dispose();
        document.Info.Subject = $"{invoice.InvoiceType} download";

        using var output = new MemoryStream();
        document.Save(output);
        return output.ToArray();
    }

    private static void DrawHeader(
        XGraphics graphics,
        InvoicePdfDocument invoice,
        int pageNumber)
    {
        var titleFont = new XFont("Arial", 19, XFontStyleEx.Bold);
        var bodyFont = new XFont("Arial", 9, XFontStyleEx.Regular);
        var strongFont = new XFont("Arial", 10, XFontStyleEx.Bold);
        graphics.DrawString("Warehouse Management System", strongFont, XBrushes.DarkSlateGray,
            new XRect(Margin, 28, 300, 20), XStringFormats.TopLeft);
        graphics.DrawString(invoice.InvoiceType.ToUpperInvariant(), titleFont, XBrushes.Black,
            new XRect(Margin, 54, 300, 30), XStringFormats.TopLeft);

        graphics.DrawString($"Invoice: {invoice.InvoiceNumber}", strongFont, XBrushes.Black,
            new XRect(355, 40, 200, 18), XStringFormats.TopRight);
        graphics.DrawString($"Date: {invoice.InvoiceDate:yyyy-MM-dd}", bodyFont, XBrushes.Black,
            new XRect(355, 61, 200, 18), XStringFormats.TopRight);
        graphics.DrawString($"Page {pageNumber}", bodyFont, XBrushes.Gray,
            new XRect(355, 80, 200, 16), XStringFormats.TopRight);
        graphics.DrawLine(XPens.DarkSlateGray, Margin, 96, PageWidth - Margin, 96);
    }

    private static double DrawCounterparty(
        XGraphics graphics,
        InvoicePdfDocument invoice)
    {
        var labelFont = new XFont("Arial", 9, XFontStyleEx.Bold);
        var valueFont = new XFont("Arial", 10, XFontStyleEx.Regular);
        graphics.DrawString(invoice.CounterpartyLabel, labelFont, XBrushes.Gray,
            new XRect(Margin, 108, 230, 16), XStringFormats.TopLeft);
        graphics.DrawString(invoice.CounterpartyName, valueFont, XBrushes.Black,
            new XRect(Margin, 126, 330, 18), XStringFormats.TopLeft);

        var detail = string.Join(" | ", new[]
        {
            invoice.CounterpartyPhone,
            invoice.CounterpartyAddress
        }.Where(value => !string.IsNullOrWhiteSpace(value)));
        if (detail.Length > 0)
        {
            var detailFont = new XFont("Arial", 8, XFontStyleEx.Regular);
            graphics.DrawString(FitText(graphics, detail, detailFont, 480), detailFont,
                XBrushes.Gray, new XRect(Margin, 146, 480, 28), XStringFormats.TopLeft);
            return 188;
        }

        return 172;
    }

    private static void DrawTableHeader(
        XGraphics graphics,
        ref double y,
        string currencyCode)
    {
        var headerFont = new XFont("Arial", 9, XFontStyleEx.Bold);
        graphics.DrawRectangle(XBrushes.Gainsboro, Margin, y, PageWidth - Margin * 2, 24);
        DrawCell(graphics, "Product", headerFont, Margin + 6, y + 3, 250, XStringAlignment.Near);
        DrawCell(graphics, "Quantity", headerFont, 300, y + 3, 65, XStringAlignment.Center);
        DrawCell(graphics, $"Unit Price ({currencyCode})", headerFont, 365, y + 3, 90, XStringAlignment.Center);
        DrawCell(graphics, $"Line Total ({currencyCode})", headerFont, 455, y + 3, 100, XStringAlignment.Center);
        y += 24;
    }

    private static void DrawLine(
        XGraphics graphics,
        InvoicePdfLine line,
        string currencyCode,
        ref double y)
    {
        var font = new XFont("Arial", 9, XFontStyleEx.Regular);
        var currency = NormalizeCurrency(currencyCode);
        DrawCell(graphics, FitText(graphics, line.ProductName, font, 240), font,
            Margin + 6, y + 5, 250, XStringAlignment.Near);
        DrawCell(graphics, line.Quantity.ToString("0.###", CultureInfo.InvariantCulture), font,
            300, y + 5, 65, XStringAlignment.Center);
        DrawCell(graphics, $"{currency} {Money(line.UnitPrice)}", font,
            365, y + 5, 90, XStringAlignment.Far);
        DrawCell(graphics, $"{currency} {Money(line.TotalPrice)}", font,
            455, y + 5, 100, XStringAlignment.Far);
        graphics.DrawLine(XPens.LightGray, Margin, y + 27, PageWidth - Margin, y + 27);
        y += 28;
    }

    private static void DrawTotals(
        XGraphics graphics,
        InvoicePdfDocument invoice,
        double y)
    {
        var labelFont = new XFont("Arial", 9, XFontStyleEx.Regular);
        var valueFont = new XFont("Arial", 10, XFontStyleEx.Bold);
        var right = PageWidth - Margin;
        y += 14;

        DrawSummaryRow(graphics, "Total", invoice.TotalAmount,
            invoice.CurrencyCode, right, y, valueFont);
        DrawSummaryRow(graphics, "Paid", invoice.PaidAmount,
            invoice.CurrencyCode, right, y + 20, labelFont);
        DrawSummaryRow(graphics, "Remaining", invoice.RemainingAmount,
            invoice.CurrencyCode, right, y + 40, valueFont);

        y += 72;
        var secondaryFont = new XFont("Arial", 8, XFontStyleEx.Regular);
        graphics.DrawString($"Payment status: {invoice.PaymentStatus}    Status: {invoice.Status}",
            labelFont, XBrushes.Black, new XRect(Margin, y, 500, 18), XStringFormats.TopLeft);
        graphics.DrawString($"Exchange rate: 1 USD = {Rate(invoice.ExchangeRate)} AFN ({invoice.ExchangeRateDate:yyyy-MM-dd})",
            secondaryFont, XBrushes.Gray, new XRect(Margin, y + 20, 500, 16), XStringFormats.TopLeft);
        graphics.DrawString(
            $"Total: USD {Money(invoice.TotalAmountUsd)} | AFN {Money(invoice.TotalAmountAfn)}",
            secondaryFont, XBrushes.Gray, new XRect(Margin, y + 38, 515, 18), XStringFormats.TopLeft);
        graphics.DrawString(
            $"Paid: USD {Money(invoice.PaidAmountUsd)} | AFN {Money(invoice.PaidAmountAfn)}",
            secondaryFont, XBrushes.Gray, new XRect(Margin, y + 56, 515, 18), XStringFormats.TopLeft);
        graphics.DrawString(
            $"Remaining: USD {Money(invoice.RemainingAmountUsd)} | AFN {Money(invoice.RemainingAmountAfn)}",
            secondaryFont, XBrushes.Gray, new XRect(Margin, y + 74, 515, 18), XStringFormats.TopLeft);

        if (!string.IsNullOrWhiteSpace(invoice.Notes))
        {
            graphics.DrawString("Notes", new XFont("Arial", 8, XFontStyleEx.Bold),
                XBrushes.Gray, new XRect(Margin, y + 100, 100, 14), XStringFormats.TopLeft);
            graphics.DrawString(FitText(graphics, invoice.Notes, secondaryFont, 500),
                secondaryFont, XBrushes.Black,
                new XRect(Margin, y + 116, 515, 30), XStringFormats.TopLeft);
        }
    }

    private static void DrawSummaryRow(
        XGraphics graphics,
        string label,
        decimal amount,
        string currencyCode,
        double right,
        double y,
        XFont font)
    {
        graphics.DrawString(label, font, XBrushes.Black,
            new XRect(right - 180, y, 80, 18), XStringFormats.TopLeft);
        graphics.DrawString($"{NormalizeCurrency(currencyCode)} {Money(amount)}", font,
            XBrushes.Black, new XRect(right - 100, y, 100, 18), XStringFormats.TopRight);
    }

    private static void DrawCell(
        XGraphics graphics,
        string text,
        XFont font,
        double x,
        double y,
        double width,
        XStringAlignment alignment)
    {
        graphics.DrawString(text, font, XBrushes.Black,
            new XRect(x, y, width, 18),
            new XStringFormat { Alignment = alignment, LineAlignment = XLineAlignment.Center });
    }

    private static string FitText(
        XGraphics graphics,
        string text,
        XFont font,
        double maximumWidth)
    {
        if (graphics.MeasureString(text, font).Width <= maximumWidth)
            return text;

        var shortened = text;
        while (shortened.Length > 3 &&
               graphics.MeasureString(shortened + "...", font).Width > maximumWidth)
            shortened = shortened[..^1];

        return shortened + "...";
    }

    private static string NormalizeCurrency(string currencyCode) =>
        currencyCode.Equals("AFN", StringComparison.OrdinalIgnoreCase) ? "AFN" : "USD";

    private static string Money(decimal amount) =>
        amount.ToString("N2", CultureInfo.InvariantCulture);

    private static string Rate(decimal amount) =>
        amount.ToString("N6", CultureInfo.InvariantCulture);
}
