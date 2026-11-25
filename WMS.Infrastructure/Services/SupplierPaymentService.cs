using Microsoft.EntityFrameworkCore;
using WMS.Core.DTOs;
using WMS.Core.Entities;
using WMS.Core.Enums;
using WMS.Core.Exceptions;
using WMS.Core.Interfaces.Repositories;
using WMS.Core.Interfaces.Services;
using WMS.Core.Utilities;

namespace WMS.Infrastructure.Services;

public class SupplierPaymentService : ISupplierPaymentService
{
    private static readonly HashSet<string> SupportedPaymentMethods =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "Cash",
            "BankTransfer",
            "Other"
        };

    private readonly ISupplierPaymentRepository _paymentRepository;
    private readonly IPurchaseInvoiceRepository _invoiceRepository;
    private readonly ISupplierRepository _supplierRepository;
    private readonly ICurrencyRepository _currencyRepository;
    private readonly IExchangeRateRepository _exchangeRateRepository;

    public SupplierPaymentService(
        ISupplierPaymentRepository paymentRepository,
        IPurchaseInvoiceRepository invoiceRepository,
        ISupplierRepository supplierRepository,
        ICurrencyRepository currencyRepository,
        IExchangeRateRepository exchangeRateRepository)
    {
        _paymentRepository = paymentRepository;
        _invoiceRepository = invoiceRepository;
        _supplierRepository = supplierRepository;
        _currencyRepository = currencyRepository;
        _exchangeRateRepository = exchangeRateRepository;
    }

    public async Task<SupplierPaymentResponse> CreateAsync(
        CreateSupplierPaymentRequest request)
    {
        ValidateRequest(request);

        var invoice = await _invoiceRepository.GetByIdAsync(request.PurchaseInvoiceId);

        if (invoice == null)
            throw new ArgumentException("Purchase invoice does not exist.");

        if (invoice.SupplierId != request.SupplierId)
            throw new ArgumentException(
                "The selected supplier does not match the purchase invoice supplier.");

        var supplier = await _supplierRepository.GetByIdAsync(request.SupplierId);

        if (supplier == null)
            throw new ArgumentException("Supplier does not exist.");

        if (invoice.Status == PurchaseInvoiceStatus.Draft)
            throw new BusinessRuleException(
                "Draft purchase invoices cannot receive payments.");

        if (invoice.Status == PurchaseInvoiceStatus.Cancelled)
            throw new BusinessRuleException(
                "Cancelled purchase invoices cannot receive payments.");

        if (invoice.Status != PurchaseInvoiceStatus.Confirmed)
            throw new BusinessRuleException(
                "Only confirmed purchase invoices can receive payments.");

        var currency = await _currencyRepository.GetByIdAsync(request.CurrencyId);

        if (currency == null || !currency.IsActive)
            throw new ArgumentException("Currency does not exist or is inactive.");

        var paymentCurrencyCode = currency.CurrencyCode.Trim().ToUpperInvariant();

        if (paymentCurrencyCode != "USD" && paymentCurrencyCode != "AFN")
            throw new ArgumentException(
                "Supplier payments support only USD or AFN.");

        var invoiceCurrencyCode = invoice.Currency?.CurrencyCode
            .Trim()
            .ToUpperInvariant();

        if (invoiceCurrencyCode != "USD" && invoiceCurrencyCode != "AFN")
            throw new BusinessRuleException(
                "The purchase invoice does not have a supported currency.");

        var paymentDate = request.PaymentDate.Date;
        var exchangeRate = await _exchangeRateRepository
            .GetUsdRateForDateAsync(paymentDate);

        if (exchangeRate == null)
            throw new ArgumentException(
                $"No USD exchange rate is available for {paymentDate:yyyy-MM-dd}.");

        var amount = Math.Round(
            request.Amount,
            2,
            MidpointRounding.AwayFromZero);

        if (amount <= 0)
            throw new ArgumentException(
                "Payment amount must be at least 0.01.");

        var (amountUsd, amountAfn) = ConvertToUsdAndAfn(
            amount,
            paymentCurrencyCode,
            exchangeRate.Rate);

        var amountInInvoiceCurrency = invoiceCurrencyCode == "USD"
            ? amountUsd
            : amountAfn;

        var remaining = invoice.RemainingAmount;

        if (amountInInvoiceCurrency <= 0)
            throw new ArgumentException(
                "The converted payment amount must be greater than zero.");

        if (amountInInvoiceCurrency > remaining)
            throw new ArgumentException(
                $"Payment exceeds the remaining invoice balance " +
                $"({remaining:0.00} {invoiceCurrencyCode}). " +
                $"Converted payment: {amountInInvoiceCurrency:0.00} {invoiceCurrencyCode}.");

        var payment = new SupplierPayment
        {
            SupplierPaymentId = Guid.NewGuid(),
            PurchaseInvoiceId = invoice.PurchaseInvoiceId,
            PurchaseInvoice = invoice,
            SupplierId = supplier.SupplierId,
            Supplier = supplier,
            CurrencyId = currency.CurrencyId,
            Currency = currency,
            Amount = amount,
            ExchangeRate = exchangeRate.Rate,
            ExchangeRateDate = exchangeRate.EffectiveDate,
            AmountUsd = amountUsd,
            AmountAfn = amountAfn,
            AmountInInvoiceCurrency = amountInInvoiceCurrency,
            PaymentDate = paymentDate,
            PaymentMethod = NormalizePaymentMethod(request.PaymentMethod),
            ReferenceNumber = request.ReferenceNumber?.Trim(),
            Notes = request.Notes?.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        invoice.PaidAmount = Math.Round(
            invoice.PaidAmount + amountInInvoiceCurrency,
            2,
            MidpointRounding.AwayFromZero);

        var (paidUsd, paidAfn) = ConvertToUsdAndAfn(
            invoice.PaidAmount,
            invoiceCurrencyCode,
            invoice.ExchangeRate);
        invoice.PaidAmountUsd = paidUsd;
        invoice.PaidAmountAfn = paidAfn;
        invoice.PaymentStatus = CalculatePaymentStatus(
            invoice.PaidAmount,
            invoice.TotalAmount);
        invoice.UpdatedAt = DateTime.UtcNow;

        await _paymentRepository.AddAsync(payment);

        try
        {
            // EF Core saves both changes in one transaction. The invoice RowVersion
            // makes concurrent payment requests conflict instead of overpaying.
            await _paymentRepository.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new BusinessRuleException(
                "The purchase invoice balance changed during payment. " +
                "Reload the invoice and try again.");
        }

        return ToResponse(payment);
    }

    public async Task<List<SupplierPaymentResponse>> GetAllAsync(
        Guid? supplierId,
        Guid? purchaseInvoiceId,
        DateTime? fromDate,
        DateTime? toDate)
    {
        ValidateDateRange(fromDate, toDate);

        var payments = await _paymentRepository.GetAllAsync(
            supplierId,
            purchaseInvoiceId,
            fromDate,
            toDate);

        return payments.Select(ToResponse).ToList();
    }

    public async Task<byte[]> ExportAsync(
        Guid? supplierId,
        Guid? purchaseInvoiceId,
        DateTime? fromDate,
        DateTime? toDate)
    {
        ValidateDateRange(fromDate, toDate);
        var payments = await _paymentRepository.GetForExportAsync(
            supplierId, purchaseInvoiceId, fromDate, toDate);
        var headers = new[]
        {
            "PaymentReference", "InvoiceNumber", "SupplierName", "PaymentCurrency",
            "PaymentAmount", "InvoiceCurrency", "AmountInInvoiceCurrency", "AmountUsd",
            "AmountAfn", "ExchangeRate", "ExchangeRateDate", "PaymentDate",
            "PaymentMethod", "Notes"
        };
        var rows = payments.Select(payment => (IReadOnlyList<object?>)[
            payment.ReferenceNumber,
            payment.InvoiceNumber,
            payment.SupplierName,
            payment.CurrencyCode,
            payment.Amount,
            payment.InvoiceCurrencyCode,
            payment.AmountInInvoiceCurrency,
            payment.AmountUsd,
            payment.AmountAfn,
            payment.ExchangeRate,
            payment.ExchangeRateDate,
            payment.PaymentDate,
            payment.PaymentMethod,
            payment.Notes
        ]);

        return ExcelExportBuilder.Create(
            "Supplier Payments", headers, rows,
            dateColumns: [11, 12], moneyColumns: [5, 7, 8, 9], rateColumns: [10]);
    }

    public async Task<SupplierPaymentResponse?> GetByIdAsync(Guid id)
    {
        var payment = await _paymentRepository.GetByIdAsync(id);
        return payment == null ? null : ToResponse(payment);
    }

    public async Task<List<SupplierPaymentResponse>?> GetBySupplierAsync(Guid supplierId)
    {
        var supplier = await _supplierRepository.GetByIdAsync(supplierId);

        if (supplier == null)
            return null;

        var payments = await _paymentRepository.GetBySupplierAsync(supplierId);
        return payments.Select(ToResponse).ToList();
    }

    public async Task<List<SupplierPaymentResponse>?> GetByInvoiceAsync(Guid purchaseInvoiceId)
    {
        var invoice = await _invoiceRepository.GetByIdAsync(purchaseInvoiceId);

        if (invoice == null)
            return null;

        var payments = await _paymentRepository.GetByInvoiceAsync(purchaseInvoiceId);
        return payments.Select(ToResponse).ToList();
    }

    private static void ValidateRequest(CreateSupplierPaymentRequest request)
    {
        if (request.SupplierId == Guid.Empty)
            throw new ArgumentException("Supplier is required.");

        if (request.PurchaseInvoiceId == Guid.Empty)
            throw new ArgumentException("Purchase invoice is required.");

        if (request.CurrencyId == Guid.Empty)
            throw new ArgumentException("Payment currency is required.");

        if (request.Amount <= 0)
            throw new ArgumentException("Payment amount must be greater than zero.");

        if (request.PaymentDate == default)
            throw new ArgumentException("Payment date is required.");

        if (string.IsNullOrWhiteSpace(request.PaymentMethod) ||
            !SupportedPaymentMethods.Contains(request.PaymentMethod.Trim()))
        {
            throw new ArgumentException(
                "Payment method must be Cash, BankTransfer, or Other.");
        }

        if (request.ReferenceNumber?.Length > 100)
            throw new ArgumentException(
                "Payment reference cannot exceed 100 characters.");

        if (request.Notes?.Length > 500)
            throw new ArgumentException(
                "Payment notes cannot exceed 500 characters.");
    }

    private static void ValidateDateRange(DateTime? fromDate, DateTime? toDate)
    {
        if (fromDate.HasValue && toDate.HasValue &&
            fromDate.Value.Date > toDate.Value.Date)
        {
            throw new ArgumentException(
                "The start date cannot be later than the end date.");
        }
    }

    private static string NormalizePaymentMethod(string method)
    {
        var trimmed = method.Trim();

        if (trimmed.Equals("cash", StringComparison.OrdinalIgnoreCase))
            return "Cash";

        if (trimmed.Equals("banktransfer", StringComparison.OrdinalIgnoreCase))
            return "BankTransfer";

        return "Other";
    }

    private static (decimal Usd, decimal Afn) ConvertToUsdAndAfn(
        decimal amount,
        string currencyCode,
        decimal exchangeRate)
        => CurrencyConverter.ConvertToUsdAndAfn(
            amount,
            currencyCode,
            exchangeRate);

    private static PaymentStatus CalculatePaymentStatus(
        decimal paidAmount,
        decimal totalAmount)
    {
        if (paidAmount <= 0)
            return PaymentStatus.Unpaid;

        return paidAmount >= totalAmount
            ? PaymentStatus.Paid
            : PaymentStatus.PartiallyPaid;
    }

    private static SupplierPaymentResponse ToResponse(SupplierPayment payment)
    {
        return new SupplierPaymentResponse
        {
            SupplierPaymentId = payment.SupplierPaymentId,
            PurchaseInvoiceId = payment.PurchaseInvoiceId,
            InvoiceNumber = payment.PurchaseInvoice?.InvoiceNumber,
            SupplierId = payment.SupplierId,
            SupplierName = payment.Supplier?.SupplierName,
            CurrencyId = payment.CurrencyId,
            CurrencyCode = payment.Currency?.CurrencyCode,
            Amount = payment.Amount,
            ExchangeRate = payment.ExchangeRate,
            ExchangeRateDate = payment.ExchangeRateDate,
            AmountUsd = payment.AmountUsd,
            AmountAfn = payment.AmountAfn,
            InvoiceCurrencyCode = payment.PurchaseInvoice?.Currency?.CurrencyCode,
            AmountInInvoiceCurrency = payment.AmountInInvoiceCurrency,
            PaymentDate = payment.PaymentDate,
            PaymentMethod = payment.PaymentMethod,
            ReferenceNumber = payment.ReferenceNumber,
            Notes = payment.Notes,
            CreatedAt = payment.CreatedAt
        };
    }
}
