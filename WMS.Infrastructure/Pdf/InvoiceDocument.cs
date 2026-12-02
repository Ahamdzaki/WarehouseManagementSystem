using QuestPDF.Fluent;

namespace WMS.Infrastructure.Pdf;

// Sales and purchase invoices; they differ only in their data.
public sealed class InvoiceDocument(InvoicePdfData data) : PersianDocumentBase
{
    protected override string Title => data.Title;
    protected override string Number => data.InvoiceNumber;
    protected override DateTime Date => data.InvoiceDate;

    protected override void ComposeBody(ColumnDescriptor column)
    {
        PartyBlock(column, data.Party);
        ItemsTable(column, data.Items, data.CurrencyCode);
        TotalsBlock(
            column,
            [
                new(PdfLabels.GrandTotal,
                    data.TotalAmountUsd, data.TotalAmountAfn, Emphasized: true),
                new(PdfLabels.Paid, data.PaidAmountUsd, data.PaidAmountAfn),
                new(PdfLabels.Remaining,
                    data.RemainingAmountUsd, data.RemainingAmountAfn, Emphasized: true)
            ],
            data.CurrencyCode);
        StatusLine(column, data.Status, data.PaymentStatus);
        ExchangeRateLine(column, data.ExchangeRate, data.ExchangeRateDate);
        NotesBlock(column, data.Notes);
        SignatureBlock(column);
    }
}
