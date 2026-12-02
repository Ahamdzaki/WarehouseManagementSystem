using WMS.Core.DTOs;
using WMS.Infrastructure.Pdf;
using L = WMS.Infrastructure.Pdf.PdfLabels;

namespace WMS.Infrastructure.Excel;

// Each export only lists its columns; PersianExcel does all the formatting.
public static class ExcelReports
{
    public static byte[] Customers(IEnumerable<CustomerExportRow> rows) =>
        PersianExcel.Create<CustomerExportRow>(L.CustomersSheet,
        [
            new(L.Name, row => row.CustomerName),
            new(L.Phone, row => row.PhoneNumber, ExcelKind.Code),
            new(L.Status, row => ActiveStatus(row.IsActive), ExcelKind.Term),
            new(L.CreatedBy, row => row.CreatedByName),
            new(L.CreatedAt, row => row.CreatedAt, ExcelKind.Timestamp)
        ], rows);

    public static byte[] Suppliers(IEnumerable<SupplierExportRow> rows) =>
        PersianExcel.Create<SupplierExportRow>(L.SuppliersSheet,
        [
            new(L.Id, row => row.SupplierId.ToString(), ExcelKind.Code),
            new(L.Name, row => row.SupplierName),
            new(L.Phone, row => row.PhoneNumber, ExcelKind.Code),
            new(L.Address, row => row.Address),
            new(L.Status, row => ActiveStatus(row.IsActive), ExcelKind.Term),
            new(L.CreatedAt, row => row.CreatedAt, ExcelKind.Timestamp)
        ], rows);

    public static byte[] Employees(IEnumerable<EmployeeExportRow> rows) =>
        PersianExcel.Create<EmployeeExportRow>(L.EmployeesSheet,
        [
            new(L.Id, row => row.EmployeeId.ToString(), ExcelKind.Code),
            new(L.Name, row => row.FullName),
            new(L.Phone, row => row.PhoneNumber, ExcelKind.Code),
            new(L.Position, row => row.Position),
            new(L.Status, row => ActiveStatus(row.IsActive), ExcelKind.Term),
            new(L.CreatedBy, row => row.CreatedByName),
            new(L.CreatedAt, row => row.CreatedAt, ExcelKind.Timestamp)
        ], rows);

    public static byte[] Inventory(IEnumerable<InventoryExportRow> rows) =>
        PersianExcel.Create<InventoryExportRow>(L.InventorySheet,
        [
            new(L.ProductName, row => row.ProductName),
            new(L.Category, row => row.CategoryName),
            new(L.UnitLabel, row => row.UnitName, ExcelKind.Term),
            new(L.InStock, row => row.QuantityInStock, ExcelKind.Number),
            new(L.PurchasePrice, row => row.PurchasePrice, ExcelKind.Money, row => row.CurrencyCode),
            new(L.SellingPrice, row => row.SellingPrice, ExcelKind.Money, row => row.CurrencyCode),
            new(L.Currency, row => row.CurrencyCode, ExcelKind.Term),
            new(L.Status, row => ActiveStatus(row.IsActive), ExcelKind.Term)
        ], rows);

    public static byte[] CustomerPayments(IEnumerable<CustomerPaymentExportRow> rows) =>
        Payments(L.CustomerPaymentsSheet, L.Customer, rows, row => new PaymentLine(
            row.ReferenceNumber, row.InvoiceNumber, row.CustomerName, row.CurrencyCode,
            row.Amount, row.InvoiceCurrencyCode, row.AmountInInvoiceCurrency,
            row.AmountUsd, row.AmountAfn, row.ExchangeRate, row.ExchangeRateDate,
            row.PaymentDate, row.PaymentMethod, row.Notes));

    public static byte[] SupplierPayments(IEnumerable<SupplierPaymentExportRow> rows) =>
        Payments(L.SupplierPaymentsSheet, L.Supplier, rows, row => new PaymentLine(
            row.ReferenceNumber, row.InvoiceNumber, row.SupplierName, row.CurrencyCode,
            row.Amount, row.InvoiceCurrencyCode, row.AmountInInvoiceCurrency,
            row.AmountUsd, row.AmountAfn, row.ExchangeRate, row.ExchangeRateDate,
            row.PaymentDate, row.PaymentMethod, row.Notes));

    public static byte[] CustomerDebts(IEnumerable<CustomerDebtSummaryResponse> rows) =>
        Debts(L.CustomerDebtsSheet, L.Customer, rows, row => new DebtLine(
            row.CustomerName, row.ConfirmedInvoiceCount,
            row.TotalInvoiceAmountUsd, row.TotalInvoiceAmountAfn,
            row.TotalPaidAmountUsd, row.TotalPaidAmountAfn,
            row.TotalRemainingDebtUsd, row.TotalRemainingDebtAfn,
            row.UnpaidInvoiceCount, row.PartiallyPaidInvoiceCount, row.FullyPaidInvoiceCount));

    public static byte[] SupplierDebts(IEnumerable<SupplierDebtSummaryResponse> rows) =>
        Debts(L.SupplierDebtsSheet, L.Supplier, rows, row => new DebtLine(
            row.SupplierName, row.ConfirmedInvoiceCount,
            row.TotalInvoiceAmountUsd, row.TotalInvoiceAmountAfn,
            row.TotalPaidAmountUsd, row.TotalPaidAmountAfn,
            row.TotalRemainingDebtUsd, row.TotalRemainingDebtAfn,
            row.UnpaidInvoiceCount, row.PartiallyPaidInvoiceCount, row.FullyPaidInvoiceCount));

    private sealed record PaymentLine(
        string? Reference, string? InvoiceNumber, string? Party, string? Currency,
        decimal Amount, string? InvoiceCurrency, decimal AmountInInvoiceCurrency,
        decimal AmountUsd, decimal AmountAfn, decimal ExchangeRate,
        DateTime ExchangeRateDate, DateTime PaymentDate, string Method, string? Notes);

    private static byte[] Payments<T>(
        string sheet, string party, IEnumerable<T> rows, Func<T, PaymentLine> line) =>
        PersianExcel.Create<PaymentLine>(sheet,
        [
            new(L.ReferenceNumber, row => row.Reference, ExcelKind.Code),
            new(L.DocumentNumber, row => row.InvoiceNumber, ExcelKind.Code),
            new(party, row => row.Party),
            new(L.PaymentCurrency, row => row.Currency, ExcelKind.Term),
            new(L.PaymentAmount, row => row.Amount, ExcelKind.Money, row => row.Currency),
            new(L.InvoiceCurrency, row => row.InvoiceCurrency, ExcelKind.Term),
            new(L.AmountInInvoiceCurrency, row => row.AmountInInvoiceCurrency,
                ExcelKind.Money, row => row.InvoiceCurrency),
            new(InCurrency(L.Amount, L.Usd), row => row.AmountUsd, ExcelKind.Usd),
            new(InCurrency(L.Amount, L.Afn), row => row.AmountAfn, ExcelKind.Afn),
            new(L.ExchangeRate, row => row.ExchangeRate, ExcelKind.Number),
            new(L.ExchangeRateDate, row => row.ExchangeRateDate, ExcelKind.Date),
            new(L.PaymentDate, row => row.PaymentDate, ExcelKind.Date),
            new(L.PaymentMethod, row => row.Method, ExcelKind.Term),
            new(L.Notes, row => row.Notes)
        ], rows.Select(line));

    private sealed record DebtLine(
        string Party, int Invoices,
        decimal TotalUsd, decimal TotalAfn, decimal PaidUsd, decimal PaidAfn,
        decimal RemainingUsd, decimal RemainingAfn,
        int Unpaid, int PartiallyPaid, int Paid);

    private static byte[] Debts<T>(
        string sheet, string party, IEnumerable<T> rows, Func<T, DebtLine> line) =>
        PersianExcel.Create<DebtLine>(sheet,
        [
            new(party, row => row.Party),
            new(L.ConfirmedInvoices, row => row.Invoices, ExcelKind.Count),
            new(InCurrency(L.GrandTotal, L.Usd), row => row.TotalUsd, ExcelKind.Usd),
            new(InCurrency(L.GrandTotal, L.Afn), row => row.TotalAfn, ExcelKind.Afn),
            new(InCurrency(L.Paid, L.Usd), row => row.PaidUsd, ExcelKind.Usd),
            new(InCurrency(L.Paid, L.Afn), row => row.PaidAfn, ExcelKind.Afn),
            new(InCurrency(L.Remaining, L.Usd), row => row.RemainingUsd, ExcelKind.Usd),
            new(InCurrency(L.Remaining, L.Afn), row => row.RemainingAfn, ExcelKind.Afn),
            new(L.UnpaidInvoices, row => row.Unpaid, ExcelKind.Count),
            new(L.PartiallyPaidInvoices, row => row.PartiallyPaid, ExcelKind.Count),
            new(L.PaidInvoices, row => row.Paid, ExcelKind.Count)
        ], rows.Select(line));

    private static string ActiveStatus(bool isActive) =>
        isActive ? "Active" : "Inactive";

    private static string InCurrency(string label, string currency) =>
        $"{label} ({currency})";
}
