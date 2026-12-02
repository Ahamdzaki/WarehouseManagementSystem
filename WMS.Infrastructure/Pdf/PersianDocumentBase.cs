using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace WMS.Infrastructure.Pdf;

// The layout shared by every printable document. A document supplies only its
// title, number, date and content.
public abstract class PersianDocumentBase : IDocument
{
    private static readonly Color Ink = Color.FromHex("#1D2939");
    private static readonly Color Muted = Color.FromHex("#667085");
    private static readonly Color Accent = Color.FromHex("#3641F5");
    private static readonly Color Line = Color.FromHex("#E4E7EC");
    private static readonly Color Soft = Color.FromHex("#F2F4F7");

    protected abstract string Title { get; }
    protected abstract string Number { get; }
    protected abstract DateTime Date { get; }

    protected abstract void ComposeBody(ColumnDescriptor column);

    public byte[] ToPdf()
    {
        PersianPdfFonts.Register();
        return this.GeneratePdf();
    }

    public DocumentMetadata GetMetadata() => new()
    {
        Title = $"{Title} {Number}",
        Author = PdfLabels.CompanyName,
        Creator = PdfLabels.CompanyName,
        Subject = Title,
        Language = "fa-AF"
    };

    public void Compose(IDocumentContainer container)
    {
        container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(40);
            page.ContentFromRightToLeft();
            page.DefaultTextStyle(style => style
                .FontFamily(PersianPdfFonts.Family)
                .FontSize(10)
                .FontColor(Ink)
                .DirectionFromRightToLeft());

            page.Header().Element(ComposeHeader);
            page.Content().PaddingVertical(16).Column(column =>
            {
                column.Spacing(16);
                ComposeBody(column);
            });
            page.Footer().Element(ComposeFooter);
        });
    }

    private void ComposeHeader(IContainer container)
    {
        container.BorderBottom(2).BorderColor(Accent).PaddingBottom(10).Row(row =>
        {
            row.RelativeItem().Column(column =>
            {
                column.Item().Text(PdfLabels.CompanyName).FontSize(22).Bold();
                column.Item().Text(Title).FontSize(15).Bold().FontColor(Accent);
            });

            row.ConstantItem(190).AlignBottom().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn();
                    columns.RelativeColumn();
                });

                void Fact(string label, Action<TextDescriptor> value)
                {
                    table.Cell().Text(label).FontColor(Muted);
                    table.Cell().AlignLeft().Text(value);
                }

                Fact(PdfLabels.DocumentNumber,
                    text => text.Span(PersianFormat.Ltr(Number)).Bold());
                Fact(PdfLabels.Date,
                    text => text.Span(PersianFormat.ShamsiDate(Date)).Bold());
                Fact(PdfLabels.Page,
                    text => text.CurrentPageNumber().Format(PersianPage).Bold());
            });
        });
    }

    private static void ComposeFooter(IContainer container)
    {
        container.BorderTop(1).BorderColor(Line).PaddingTop(8).Row(row =>
        {
            row.RelativeItem().Text(text =>
            {
                text.DefaultTextStyle(style => style.FontSize(8).FontColor(Muted));
                text.Span($"{PdfLabels.Page} ");
                text.CurrentPageNumber().Format(PersianPage);
                text.Span($" {PdfLabels.Of} ");
                text.TotalPages().Format(PersianPage);
            });
            row.RelativeItem().AlignLeft().Text(
                    $"{PdfLabels.PrintedAt}: {PersianFormat.ShamsiDateTime(PersianFormat.KabulNow())}")
                .FontSize(8).FontColor(Muted);
        });
    }

    protected static void PartyBlock(ColumnDescriptor column, PdfParty party)
    {
        column.Item().Background(Soft).CornerRadius(6).Padding(12).Column(block =>
        {
            block.Spacing(3);
            block.Item().Text(party.Label).FontSize(9).FontColor(Muted);
            block.Item().Text(party.Name).FontSize(13).Bold();

            if (!string.IsNullOrWhiteSpace(party.Phone))
                block.Item().Text(
                    $"{PdfLabels.Phone}: {PersianFormat.Ltr(PersianFormat.ToPersianDigits(party.Phone.Trim()))}");

            if (!string.IsNullOrWhiteSpace(party.Address))
                block.Item().Text(
                    $"{PdfLabels.Address}: {PersianFormat.ToPersianDigits(party.Address.Trim())}");
        });
    }

    protected static void ItemsTable(
        ColumnDescriptor column,
        IReadOnlyList<PdfItem> items,
        string currency)
    {
        column.Item().Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.ConstantColumn(40);
                columns.RelativeColumn(4);
                columns.RelativeColumn(1.5f);
                columns.RelativeColumn(2.5f);
                columns.RelativeColumn(2.5f);
            });

            table.Header(header =>
            {
                foreach (var label in new[]
                {
                    PdfLabels.RowNumber, PdfLabels.ProductName, PdfLabels.Quantity,
                    PdfLabels.UnitPrice, PdfLabels.LineTotal
                })
                    header.Cell().Background(Accent).PaddingVertical(7)
                        .PaddingHorizontal(8).AlignRight().Text(label)
                        .Bold().FontColor(Colors.White);
            });

            for (var i = 0; i < items.Count; i++)
            {
                var item = items[i];
                var background = i % 2 == 0 ? Colors.White : Soft;

                IContainer Cell() => table.Cell().Background(background)
                    .BorderBottom(1).BorderColor(Line)
                    .PaddingVertical(7).PaddingHorizontal(8).AlignRight();

                Cell().Text(PersianFormat.Number(i + 1));
                Cell().Text(item.ProductName);
                Cell().Text(PersianFormat.Number(item.Quantity));
                var lineCurrency = string.IsNullOrWhiteSpace(item.Currency)
                    ? currency
                    : item.Currency;
                var foreign = !lineCurrency.Trim().Equals(
                    currency.Trim(), StringComparison.OrdinalIgnoreCase);

                Cell().Text(PersianFormat.Money(item.UnitPrice, lineCurrency));
                Cell().Column(total =>
                {
                    total.Item().Text(PersianFormat.Money(item.TotalPrice, lineCurrency)).Bold();
                    if (foreign)
                        total.Item().Text(PersianFormat.Money(item.InvoiceTotal, currency))
                            .FontSize(8).FontColor(Muted);
                });
            }
        });
    }

    // Stays on the left; the document currency comes first.
    protected static void TotalsBlock(
        ColumnDescriptor column,
        IReadOnlyList<PdfTotal> totals,
        string currency)
    {
        var isAfn = currency.Trim().Equals(
            "AFN", StringComparison.OrdinalIgnoreCase);

        column.Item().ShowEntire().AlignLeft().Width(320)
            .Border(1).BorderColor(Line).Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn(2);
                columns.RelativeColumn(3);
                columns.RelativeColumn(3);
            });

            foreach (var total in totals)
            {
                var usd = PersianFormat.Money(total.Usd, "USD");
                var afn = PersianFormat.Money(total.Afn, "AFN");

                void Cell(string value, bool muted = false)
                {
                    var text = table.Cell()
                        .Background(total.Emphasized ? Soft : Colors.White)
                        .PaddingVertical(6).PaddingHorizontal(8)
                        .AlignRight().Text(value);

                    if (total.Emphasized && !muted)
                        text.Bold();
                    if (muted)
                        text.FontColor(Muted);
                }

                Cell(total.Label);
                Cell(isAfn ? afn : usd);
                Cell(isAfn ? usd : afn, muted: true);
            }
        });
    }

    protected static void ExchangeRateLine(
        ColumnDescriptor column, decimal rate, DateTime rateDate)
    {
        if (rate <= 0)
            return;

        column.Item().Text(
                $"{PdfLabels.ExchangeRate}: {PersianFormat.Number(1)} {PdfLabels.Usd} = " +
                $"{PersianFormat.Number(rate)} {PdfLabels.Afn} ({PersianFormat.ShamsiDate(rateDate)})")
            .FontSize(9).FontColor(Muted);
    }

    protected static void StatusLine(
        ColumnDescriptor column, string status, string paymentStatus)
    {
        column.Item().Row(row =>
        {
            row.Spacing(24);

            void Fact(string label, string value) =>
                row.AutoItem().Text(text =>
                {
                    text.Span($"{label}: ").FontColor(Muted);
                    text.Span(PdfLabels.Translate(value)).Bold();
                });

            Fact(PdfLabels.Status, status);
            Fact(PdfLabels.PaymentStatus, paymentStatus);
        });
    }

    protected static void NotesBlock(ColumnDescriptor column, string? notes)
    {
        if (string.IsNullOrWhiteSpace(notes))
            return;

        column.Item().Column(block =>
        {
            block.Item().Text(PdfLabels.Notes).FontSize(9).Bold().FontColor(Muted);
            block.Item().Text(notes.Trim());
        });
    }

    protected static void SignatureBlock(ColumnDescriptor column)
    {
        column.Item().ShowEntire().PaddingTop(36).Row(row =>
        {
            row.Spacing(60);

            foreach (var label in new[] { PdfLabels.Signature, PdfLabels.Stamp })
                row.RelativeItem().BorderTop(1).BorderColor(Muted).PaddingTop(4)
                    .AlignCenter().Text(label).FontColor(Muted);
        });
    }

    private static string PersianPage(int? page) =>
        PersianFormat.ToPersianDigits($"{page}");
}
