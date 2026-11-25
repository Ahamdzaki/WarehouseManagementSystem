using Microsoft.EntityFrameworkCore;
using WMS.Core.DTOs;
using WMS.Core.Entities;
using WMS.Core.Enums;
using WMS.Core.Exceptions;
using WMS.Core.Interfaces.Repositories;
using WMS.Core.Interfaces.Services;
using WMS.Core.Utilities;

namespace WMS.Infrastructure.Services;

public class CustomerPaymentService : ICustomerPaymentService
{
    private static readonly HashSet<string> SupportedPaymentMethods =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "Cash",
            "BankTransfer",
            "Other"
        };

    private readonly ICustomerPaymentRepository _paymentRepository;
    private readonly ISalesInvoiceRepository _invoiceRepository;
    private readonly ICustomerRepository _customerRepository;
    private readonly ICurrencyRepository _currencyRepository;
    private readonly IExchangeRateRepository _exchangeRateRepository;

    public CustomerPaymentService(
        ICustomerPaymentRepository paymentRepository,
        ISalesInvoiceRepository invoiceRepository,
        ICustomerRepository customerRepository,
        ICurrencyRepository currencyRepository,
        IExchangeRateRepository exchangeRateRepository)
    {
        _paymentRepository = paymentRepository;
        _invoiceRepository = invoiceRepository;
        _customerRepository = customerRepository;
        _currencyRepository = currencyRepository;
        _exchangeRateRepository = exchangeRateRepository;
    }

    public Task<CustomerPaymentResponse?> CreateAsync(
        CreateCustomerPaymentRequest request)
    {
        return CreateCoreAsync(
            request.SalesInvoiceId,
            request.CurrencyId,
            request.Amount,
            request.PaymentDate,
            request.PaymentMethod,
            request.ReferenceNumber,
            request.Notes);
    }

    public async Task<CustomerPaymentResponse?> AddLegacyPaymentAsync(
        Guid salesInvoiceId,
        AddPaymentRequest request)
    {
        var invoice = await _invoiceRepository.GetByIdAsync(salesInvoiceId);

        if (invoice == null)
            return null;

        return await CreateCoreAsync(
            salesInvoiceId,
            request.CurrencyId,
            request.Amount,
            DateTime.UtcNow.Date,
            "Cash",
            null,
            null);
    }

    public async Task<List<CustomerPaymentResponse>> GetAllAsync(
        Guid? customerId,
        Guid? salesInvoiceId,
        DateTime? fromDate,
        DateTime? toDate)
    {
        ValidateDateRange(fromDate, toDate);

        var payments = await _paymentRepository.GetAllAsync(
            customerId,
            salesInvoiceId,
            fromDate,
            toDate);

        return payments.Select(ToResponse).ToList();
    }

    public async Task<byte[]> ExportAsync(
        Guid? customerId,
        Guid? salesInvoiceId,
        DateTime? fromDate,
        DateTime? toDate)
    {
        ValidateDateRange(fromDate, toDate);
        var payments = await _paymentRepository.GetForExportAsync(
            customerId, salesInvoiceId, fromDate, toDate);
        var headers = new[]
        {
            "PaymentReference", "InvoiceNumber", "CustomerName", "PaymentCurrency",
            "PaymentAmount", "InvoiceCurrency", "AmountInInvoiceCurrency", "AmountUsd",
            "AmountAfn", "ExchangeRate", "ExchangeRateDate", "PaymentDate",
            "PaymentMethod", "Notes"
        };
        var rows = payments.Select(payment => (IReadOnlyList<object?>)[
            payment.ReferenceNumber,
            payment.InvoiceNumber,
            payment.CustomerName,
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
            "Customer Payments", headers, rows,
            dateColumns: [11, 12], moneyColumns: [5, 7, 8, 9], rateColumns: [10]);
    }

    public async Task<CustomerPaymentResponse?> GetByIdAsync(Guid id)
    {
        var payment = await _paymentRepository.GetByIdAsync(id);
        return payment == null ? null : ToResponse(payment);
    }

    public async Task<List<CustomerPaymentResponse>?> GetByCustomerAsync(
        Guid customerId)
    {
        if (await _customerRepository.GetByIdAsync(customerId) == null)
            return null;

        var payments = await _paymentRepository.GetByCustomerAsync(customerId);
        return payments.Select(ToResponse).ToList();
    }

    public async Task<List<CustomerPaymentResponse>?> GetByInvoiceAsync(
        Guid salesInvoiceId)
    {
        if (await _invoiceRepository.GetByIdAsync(salesInvoiceId) == null)
            return null;

        var payments = await _paymentRepository.GetByInvoiceAsync(salesInvoiceId);
        return payments.Select(ToResponse).ToList();
    }

    private async Task<CustomerPaymentResponse?> CreateCoreAsync(
        Guid salesInvoiceId,
        Guid? currencyId,
        decimal requestedAmount,
        DateTime? requestedPaymentDate,
        string? paymentMethod,
        string? referenceNumber,
        string? notes)
    {
        if (salesInvoiceId == Guid.Empty)
            throw new ArgumentException("Sales invoice is required.");

        if (requestedAmount <= 0)
            throw new ArgumentException("Payment amount must be greater than zero.");

        if (string.IsNullOrWhiteSpace(paymentMethod) ||
            !SupportedPaymentMethods.Contains(paymentMethod.Trim()))
        {
            throw new ArgumentException(
                "Payment method must be Cash, BankTransfer, or Other.");
        }

        if (referenceNumber?.Length > 100)
            throw new ArgumentException("Payment reference cannot exceed 100 characters.");

        if (notes?.Length > 500)
            throw new ArgumentException("Payment notes cannot exceed 500 characters.");

        var invoice = await _invoiceRepository.GetByIdAsync(salesInvoiceId);

        if (invoice == null)
            return null;

        if (invoice.Customer == null)
            throw new BusinessRuleException(
                "The sales invoice is not linked to an existing customer.");

        if (invoice.Status != InvoiceStatus.Confirmed)
            throw new BusinessRuleException(
                "Only confirmed sales invoices can receive payments.");

        var paymentDate = requestedPaymentDate?.Date ?? DateTime.UtcNow.Date;

        if (paymentDate == default || paymentDate > DateTime.UtcNow.Date)
            throw new ArgumentException(
                "Payment date must be a valid date that is not in the future.");

        var actualCurrencyId = currencyId ?? invoice.CurrencyId;
        if (actualCurrencyId == Guid.Empty)
            throw new ArgumentException("Payment currency is required.");

        var currency = await _currencyRepository.GetByIdAsync(actualCurrencyId);

        if (currency == null || !currency.IsActive)
            throw new ArgumentException("Currency does not exist or is inactive.");

        var paymentCurrencyCode = currency.CurrencyCode.Trim().ToUpperInvariant();
        if (paymentCurrencyCode != "USD" && paymentCurrencyCode != "AFN")
            throw new ArgumentException("Customer payments support only USD or AFN.");

        var invoiceCurrencyCode = invoice.Currency?.CurrencyCode
            .Trim()
            .ToUpperInvariant();
        if (invoiceCurrencyCode != "USD" && invoiceCurrencyCode != "AFN")
            throw new BusinessRuleException(
                "The sales invoice does not have a supported currency.");

        var rate = await _exchangeRateRepository.GetUsdRateForDateAsync(paymentDate);
        if (rate == null)
            throw new ArgumentException(
                $"No USD exchange rate is available for {paymentDate:yyyy-MM-dd}.");

        var amount = Math.Round(requestedAmount, 2, MidpointRounding.AwayFromZero);
        if (amount <= 0)
            throw new ArgumentException("Payment amount must be at least 0.01.");

        var (amountUsd, amountAfn) = CurrencyConverter.ConvertToUsdAndAfn(
            amount,
            paymentCurrencyCode,
            rate.Rate);

        var amountInInvoiceCurrency = invoiceCurrencyCode == "USD"
            ? amountUsd
            : amountAfn;

        var remaining = Math.Round(
            invoice.TotalAmount - invoice.PaidAmount,
            2,
            MidpointRounding.AwayFromZero);

        if (amountInInvoiceCurrency <= 0)
            throw new ArgumentException(
                "The converted payment amount must be greater than zero.");

        if (amountInInvoiceCurrency > remaining)
            throw new ArgumentException(
                $"Payment exceeds the remaining invoice balance ({remaining:0.00} " +
                $"{invoiceCurrencyCode}). Converted payment: " +
                $"{amountInInvoiceCurrency:0.00} {invoiceCurrencyCode}.");

        var payment = new CustomerPayment
        {
            CustomerPaymentId = Guid.NewGuid(),
            SalesInvoiceId = invoice.SalesInvoiceId,
            SalesInvoice = invoice,
            CurrencyId = currency.CurrencyId,
            Currency = currency,
            Amount = amount,
            ExchangeRate = rate.Rate,
            ExchangeRateDate = rate.EffectiveDate,
            AmountUsd = amountUsd,
            AmountAfn = amountAfn,
            AmountInInvoiceCurrency = amountInInvoiceCurrency,
            PaymentDate = paymentDate,
            PaymentMethod = NormalizePaymentMethod(paymentMethod!),
            ReferenceNumber = referenceNumber?.Trim(),
            Notes = notes?.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        invoice.PaidAmount = Math.Round(
            invoice.PaidAmount + amountInInvoiceCurrency,
            2,
            MidpointRounding.AwayFromZero);

        var (paidUsd, paidAfn) = CurrencyConverter.ConvertToUsdAndAfn(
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
            await _paymentRepository.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new BusinessRuleException(
                "The sales invoice balance changed during payment. " +
                "Reload the invoice and try again.");
        }

        return ToResponse(payment);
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
        if (method.Equals("cash", StringComparison.OrdinalIgnoreCase))
            return "Cash";
        if (method.Equals("banktransfer", StringComparison.OrdinalIgnoreCase))
            return "BankTransfer";
        return "Other";
    }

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

    private static CustomerPaymentResponse ToResponse(CustomerPayment payment)
    {
        var invoice = payment.SalesInvoice!;
        return new CustomerPaymentResponse
        {
            CustomerPaymentId = payment.CustomerPaymentId,
            SalesInvoiceId = payment.SalesInvoiceId,
            InvoiceNumber = invoice.InvoiceNumber,
            CustomerId = invoice.CustomerId,
            CustomerName = invoice.Customer?.CustomerName,
            CurrencyId = payment.CurrencyId,
            CurrencyCode = payment.Currency?.CurrencyCode,
            Amount = payment.Amount,
            ExchangeRate = payment.ExchangeRate,
            ExchangeRateDate = payment.ExchangeRateDate,
            AmountUsd = payment.AmountUsd,
            AmountAfn = payment.AmountAfn,
            InvoiceCurrencyCode = invoice.Currency?.CurrencyCode,
            AmountInInvoiceCurrency = payment.AmountInInvoiceCurrency,
            PaymentDate = payment.PaymentDate,
            PaymentMethod = payment.PaymentMethod,
            ReferenceNumber = payment.ReferenceNumber,
            Notes = payment.Notes,
            CreatedAt = payment.CreatedAt
        };
    }
}
