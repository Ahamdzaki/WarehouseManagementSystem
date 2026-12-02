namespace WMS.Infrastructure.Pdf;

public sealed record PdfParty(
    string Label,
    string Name,
    string? Phone,
    string? Address);

// A line in its own currency, with its total in the invoice currency.
public sealed record PdfItem(
    string ProductName,
    decimal Quantity,
    decimal UnitPrice,
    decimal TotalPrice,
    string Currency,
    decimal InvoiceTotal);

// One totals row, with the amounts stored on the document.
public sealed record PdfTotal(
    string Label,
    decimal Usd,
    decimal Afn,
    bool Emphasized = false);

public sealed record InvoicePdfData(
    string Title,
    string InvoiceNumber,
    DateTime InvoiceDate,
    PdfParty Party,
    string CurrencyCode,
    decimal ExchangeRate,
    DateTime ExchangeRateDate,
    string Status,
    string PaymentStatus,
    decimal TotalAmountUsd,
    decimal TotalAmountAfn,
    decimal PaidAmountUsd,
    decimal PaidAmountAfn,
    decimal RemainingAmountUsd,
    decimal RemainingAmountAfn,
    string? Notes,
    IReadOnlyList<PdfItem> Items);
