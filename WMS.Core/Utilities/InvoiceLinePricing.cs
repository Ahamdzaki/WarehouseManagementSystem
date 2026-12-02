namespace WMS.Core.Utilities;

// One invoice line, priced in its own currency (USD or AFN) and converted to
// the invoice currency. Sales and purchase invoices use the same rules.
public sealed record PricedInvoiceLine(
    string LineCurrencyCode,
    decimal LineUnitPrice,
    decimal LineTotal,
    decimal UnitPriceUsd,
    decimal UnitPriceAfn,
    decimal TotalPriceUsd,
    decimal TotalPriceAfn,
    decimal UnitPrice,
    decimal TotalPrice);

public static class InvoiceLinePricing
{
    public static string NormalizeCurrency(string? code)
    {
        var value = code?.Trim().ToUpperInvariant();
        return value is "USD" or "AFN"
            ? value
            : throw new ArgumentException(
                "Invoice lines support only USD or AFN prices.");
    }

    // The line total is computed from the original price in the line's own
    // currency and rounded once; the other currency is converted from that
    // total and rounded once. Neither amount is derived from a rounded one.
    public static PricedInvoiceLine Price(
        decimal quantity,
        decimal unitPrice,
        string lineCurrencyCode,
        string invoiceCurrencyCode,
        decimal exchangeRate)
    {
        var lineCode = NormalizeCurrency(lineCurrencyCode);
        var invoiceCode = NormalizeCurrency(invoiceCurrencyCode);

        var unit = unitPrice;
        var total = Round(quantity * unitPrice);

        var (unitUsd, unitAfn) =
            CurrencyConverter.ConvertToUsdAndAfn(unit, lineCode, exchangeRate);
        var (totalUsd, totalAfn) =
            CurrencyConverter.ConvertToUsdAndAfn(total, lineCode, exchangeRate);

        var inUsd = invoiceCode == "USD";
        return new PricedInvoiceLine(
            lineCode,
            unit,
            total,
            unitUsd,
            unitAfn,
            totalUsd,
            totalAfn,
            inUsd ? unitUsd : unitAfn,
            inUsd ? totalUsd : totalAfn);
    }

    // Invoice totals in each currency are the sums of the line totals in that
    // currency, never one currency's total converted to the other.
    public static (decimal Usd, decimal Afn) SumTotals(
        IEnumerable<(decimal Usd, decimal Afn)> lines)
    {
        decimal usd = 0, afn = 0;
        foreach (var (lineUsd, lineAfn) in lines)
        {
            usd += lineUsd;
            afn += lineAfn;
        }
        return (usd, afn);
    }

    // Adds one payment, already converted once to USD and AFN, to an
    // invoice's paid amounts. When the invoice is fully paid, paid equals the
    // totals so both remaining amounts are exactly zero.
    public static (decimal Usd, decimal Afn) AddPayment(
        decimal paidUsd,
        decimal paidAfn,
        decimal paymentUsd,
        decimal paymentAfn,
        decimal paidInInvoiceCurrency,
        decimal totalInInvoiceCurrency,
        decimal totalUsd,
        decimal totalAfn)
    {
        if (paidInInvoiceCurrency >= totalInInvoiceCurrency)
            return (totalUsd, totalAfn);

        return (
            Math.Min(paidUsd + paymentUsd, totalUsd),
            Math.Min(paidAfn + paymentAfn, totalAfn));
    }

    // A payment in the other currency can only be entered to the cent, so the
    // full balance converts back up to half a cent away from it (for USD paid
    // on an AFN invoice, half a cent times the rate). A payment within that
    // rounding settles the balance exactly instead of leaving a few cents or
    // being rejected as too much.
    public static decimal SettleAgainstRemaining(
        decimal amountInInvoiceCurrency,
        decimal remaining,
        string paymentCurrencyCode,
        string invoiceCurrencyCode,
        decimal exchangeRate)
    {
        var payment = NormalizeCurrency(paymentCurrencyCode);
        var invoice = NormalizeCurrency(invoiceCurrencyCode);
        if (payment == invoice || remaining <= 0)
            return amountInInvoiceCurrency;

        var tolerance = payment == "USD"
            ? 0.005m * exchangeRate
            : 0.005m;
        return Math.Abs(amountInInvoiceCurrency - remaining) <= tolerance
            ? remaining
            : amountInInvoiceCurrency;
    }

    // Remaining in each currency: the stored total minus paid in that currency.
    public static (decimal Usd, decimal Afn) Remaining(
        decimal totalUsd,
        decimal totalAfn,
        decimal paidUsd,
        decimal paidAfn)
        => (Math.Max(totalUsd - paidUsd, 0m), Math.Max(totalAfn - paidAfn, 0m));

    // A price in one currency expressed in the other, with the invoice rate.
    public static decimal ConvertPrice(
        decimal amount,
        string fromCurrencyCode,
        string toCurrencyCode,
        decimal exchangeRate)
    {
        var (usd, afn) = CurrencyConverter.ConvertToUsdAndAfn(
            amount, NormalizeCurrency(fromCurrencyCode), exchangeRate);
        return NormalizeCurrency(toCurrencyCode) == "USD" ? usd : afn;
    }

    private static decimal Round(decimal value) =>
        Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
