
using Microsoft.EntityFrameworkCore;
using WMS.Core.DTOs;
using WMS.Core.Entities;
using WMS.Core.Enums;
using WMS.Core.Exceptions;
using WMS.Core.Interfaces.Repositories;
using WMS.Core.Interfaces.Services;
using WMS.Core.Utilities;
using WMS.Infrastructure.Pdf;

namespace WMS.Infrastructure.Services;

public class SalesInvoiceService : ISalesInvoiceService
{
    private readonly ISalesInvoiceRepository _invoiceRepository;
    private readonly ICustomerRepository _customerRepository;
    private readonly ICurrencyRepository _currencyRepository;
    private readonly IProductRepository _productRepository;
    private readonly IExchangeRateRepository _exchangeRateRepository;
    private readonly IStockService _stockService;
    private readonly ICustomerPaymentService _customerPaymentService;

    public SalesInvoiceService(
        ISalesInvoiceRepository invoiceRepository,
        ICustomerRepository customerRepository,
        ICurrencyRepository currencyRepository,
        IProductRepository productRepository,
        IExchangeRateRepository exchangeRateRepository,
        IStockService stockService,
        ICustomerPaymentService customerPaymentService)
    {
        _invoiceRepository = invoiceRepository;
        _customerRepository = customerRepository;
        _currencyRepository = currencyRepository;
        _productRepository = productRepository;
        _exchangeRateRepository = exchangeRateRepository;
        _stockService = stockService;
        _customerPaymentService = customerPaymentService;
    }

    // Get all invoices.
    public async Task<List<SalesInvoiceResponse>> GetAllAsync()
    {
        var invoices = await _invoiceRepository.GetAllAsync();

        return invoices.Select(ToResponse).ToList();
    }

    // Get one invoice by ID.
    public async Task<SalesInvoiceResponse?> GetByIdAsync(Guid id)
    {
        var invoice = await _invoiceRepository.GetByIdAsync(id);

        return invoice == null ? null : ToResponse(invoice);
    }

    public async Task<(string InvoiceNumber, byte[] Content)?> DownloadPdfAsync(Guid id)
    {
        var invoice = await GetByIdAsync(id);
        if (invoice == null)
            return null;

        var pdf = new InvoiceDocument(new InvoicePdfData(
            PdfLabels.SalesInvoice,
            invoice.InvoiceNumber,
            invoice.InvoiceDate,
            new PdfParty(
                PdfLabels.Customer,
                invoice.CustomerName ?? string.Empty,
                invoice.CustomerPhoneNumber,
                invoice.CustomerAddress),
            invoice.CurrencyCode ?? string.Empty,
            invoice.ExchangeRate,
            invoice.ExchangeRateDate,
            invoice.Status,
            invoice.PaymentStatus,
            invoice.TotalAmountUsd,
            invoice.TotalAmountAfn,
            invoice.PaidAmountUsd,
            invoice.PaidAmountAfn,
            invoice.RemainingAmountUsd,
            invoice.RemainingAmountAfn,
            invoice.Notes,
            invoice.Items.Select(item => new PdfItem(
                item.ProductName ?? string.Empty,
                item.Quantity,
                item.LineUnitPrice,
                item.LineTotal,
                item.LineCurrencyCode,
                item.TotalPrice)).ToList())).ToPdf();

        return (invoice.InvoiceNumber, pdf);
    }

    // Create a new invoice. It starts as Draft and does not affect stock.
    public async Task<SalesInvoiceResponse> CreateAsync(
        CreateSalesInvoiceRequest request)
    {
        var invoiceDate = (request.InvoiceDate ?? KabulClock.Today).Date;
        KabulClock.EnsureNotFuture(invoiceDate, "Invoice date");

        var (customer, currency) = await LoadHeaderAsync(
            request.CustomerId,
            request.CurrencyId);
        var (exchangeRate, exchangeRateDate, manualRate) =
            await ResolveRateAsync(invoiceDate, request.ExchangeRate);

        var items = await BuildItemsAsync(
            request.Items,
            currency.CurrencyCode,
            exchangeRate);

        var totalAmount = items.Sum(i => i.TotalPrice);
        var (totalAmountUsd, totalAmountAfn) = InvoiceLinePricing.SumTotals(
            items.Select(i => (i.TotalPriceUsd, i.TotalPriceAfn)));

        var invoice = new SalesInvoice
        {
            SalesInvoiceId = Guid.NewGuid(),
            InvoiceNumber = await _invoiceRepository.GetNextInvoiceNumberAsync(),

            CustomerId = customer.CustomerId,
            Customer = customer,

            CurrencyId = currency.CurrencyId,
            Currency = currency,

            InvoiceDate = invoiceDate,
            Notes = request.Notes,

            Status = InvoiceStatus.Draft,

            PaidAmount = 0,
            TotalAmount = totalAmount,
            ExchangeRate = exchangeRate,
            ExchangeRateDate = exchangeRateDate,
            ExchangeRateIsManual = manualRate,
            TotalAmountUsd = totalAmountUsd,
            TotalAmountAfn = totalAmountAfn,
            PaidAmountUsd = 0,
            PaidAmountAfn = 0,

            CreatedAt = DateTime.UtcNow,
            Items = items
        };

        await _invoiceRepository.AddAsync(invoice);

        await SaveAsync();

        return ToResponse(invoice);
    }

    // Edit a draft invoice.
    // The new items replace the old items.
    public async Task<SalesInvoiceResponse?> UpdateAsync(
        Guid id,
        UpdateSalesInvoiceRequest request)
    {
        var invoice = await _invoiceRepository.GetByIdAsync(id);

        if (invoice == null)
            return null;

        if (invoice.Status != InvoiceStatus.Draft)
            throw new BusinessRuleException(
                "Only a draft invoice can be edited.");

        var invoiceDate =
            (request.InvoiceDate ?? invoice.InvoiceDate).Date;
        KabulClock.EnsureNotFuture(invoiceDate, "Invoice date");

        var (customer, currency) = await LoadHeaderAsync(
            request.CustomerId,
            request.CurrencyId);
        var (exchangeRate, exchangeRateDate, manualRate) =
            await ResolveRateAsync(invoiceDate, request.ExchangeRate);

        var items = await BuildItemsAsync(
            request.Items,
            currency.CurrencyCode,
            exchangeRate);

        var totalAmount = items.Sum(i => i.TotalPrice);
        var (totalAmountUsd, totalAmountAfn) = InvoiceLinePricing.SumTotals(
            items.Select(i => (i.TotalPriceUsd, i.TotalPriceAfn)));

        invoice.CustomerId = customer.CustomerId;
        invoice.Customer = customer;

        invoice.CurrencyId = currency.CurrencyId;
        invoice.Currency = currency;

        invoice.InvoiceDate = invoiceDate;

        invoice.Notes = request.Notes;

        invoice.ExchangeRate = exchangeRate;
        invoice.ExchangeRateDate = exchangeRateDate;
        invoice.ExchangeRateIsManual = manualRate;

        // Replace the old invoice items.
        invoice.Items.Clear();

        foreach (var item in items)
            invoice.Items.Add(item);

        invoice.TotalAmount = totalAmount;
        invoice.TotalAmountUsd = totalAmountUsd;
        invoice.TotalAmountAfn = totalAmountAfn;

        // Only drafts are edited, and drafts have no payments.
        invoice.PaidAmountUsd = 0;
        invoice.PaidAmountAfn = 0;

        invoice.UpdatedAt = DateTime.UtcNow;

        await SaveAsync();

        return ToResponse(invoice);
    }

    // Confirm a draft invoice and reduce product stock.
    public async Task<SalesInvoiceResponse?> ConfirmAsync(Guid id)
    {
        var invoice = await _invoiceRepository.GetByIdAsync(id);

        if (invoice == null)
            return null;

        if (invoice.Status != InvoiceStatus.Draft)
            throw new BusinessRuleException(
                "Only a draft invoice can be confirmed.");

        if (invoice.Items.Count == 0)
            throw new BusinessRuleException(
                "The invoice has no items.");

        if (invoice.Customer == null || !invoice.Customer.IsActive)
            throw new BusinessRuleException(
                "The customer is inactive.");

        // Group duplicate products and calculate required quantities.
        var needed = invoice.Items
            .GroupBy(i => i.ProductId)
            .Select(g => new
            {
                Product = g.First().Product!,
                Quantity = g.Sum(i => i.Quantity)
            })
            .ToList();

        // Validate all products before changing any stock.
        foreach (var line in needed)
        {
            if (!line.Product.IsActive)
                throw new BusinessRuleException(
                    $"Product '{line.Product.ProductName}' is inactive.");

            if (line.Product.QuantityInStock < line.Quantity)
                throw new BusinessRuleException(
                    $"Not enough stock for '{line.Product.ProductName}'. " +
                    $"Available: {line.Product.QuantityInStock}, " +
                    $"needed: {line.Quantity}.");
        }

        // Record stock movements instead of changing stock directly.
        foreach (var line in needed)
        {
            await _stockService.RecordMovementAsync(
                line.Product,
                StockMovementType.Sale,
                -line.Quantity,
                invoice.InvoiceNumber,
                "Stock reduced after sales invoice confirmation.");
        }

        invoice.Status = InvoiceStatus.Confirmed;
        invoice.UpdatedAt = DateTime.UtcNow;

        // Saves invoice, stock changes, and movements together.
        await SaveAsync();

        return ToResponse(invoice);
    }

    // Cancel an invoice.
    // If it was confirmed, return its stock.
    public async Task<SalesInvoiceResponse?> CancelAsync(Guid id)
    {
        var invoice = await _invoiceRepository.GetByIdAsync(id);

        if (invoice == null)
            return null;

        if (invoice.Status == InvoiceStatus.Cancelled)
            throw new BusinessRuleException(
                "The invoice is already cancelled.");

        if (invoice.Status == InvoiceStatus.Confirmed)
        {
            if (invoice.PaidAmount > 0)
                throw new BusinessRuleException(
                    "This invoice already has payments. Refund them before cancelling.");

            // Group duplicate products and return their quantities.
            var returnedProducts = invoice.Items
                .GroupBy(i => i.ProductId)
                .Select(g => new
                {
                    Product = g.First().Product!,
                    Quantity = g.Sum(i => i.Quantity)
                })
                .ToList();

            foreach (var line in returnedProducts)
            {
                await _stockService.RecordMovementAsync(
                    line.Product,
                    StockMovementType.SaleCancelled,
                    line.Quantity,
                    invoice.InvoiceNumber,
                    "Stock returned after sales invoice cancellation.");
            }
        }

        invoice.Status = InvoiceStatus.Cancelled;
        invoice.UpdatedAt = DateTime.UtcNow;

        await SaveAsync();

        return ToResponse(invoice);
    }

    // Keep the existing route compatible while recording a payment history row.
    public async Task<SalesInvoiceResponse?> AddPaymentAsync(
        Guid id,
        AddPaymentRequest request)
    {
        var payment = await _customerPaymentService.AddLegacyPaymentAsync(id, request);
        if (payment == null)
            return null;

        var invoice = await _invoiceRepository.GetByIdAsync(id);
        return invoice == null ? null : ToResponse(invoice);
    }

    // ---------------------------------------------------------------
    // Helpers
    // ---------------------------------------------------------------

    // Load customer and currency.
    private async Task<(Customer Customer, Currency Currency)> LoadHeaderAsync(
        Guid customerId,
        Guid currencyId)
    {
        var customer = await _customerRepository.GetByIdAsync(customerId);

        if (customer == null || !customer.IsActive)
            throw new ArgumentException(
                "Customer does not exist or is inactive.");

        var currency = await _currencyRepository.GetByIdAsync(currencyId);

        if (currency == null || !currency.IsActive)
            throw new ArgumentException(
                "Currency does not exist or is inactive.");

        var currencyCode = currency.CurrencyCode.Trim().ToUpperInvariant();

        if (currencyCode != "USD" && currencyCode != "AFN")
            throw new ArgumentException(
                "Sales invoices support only USD or AFN currency.");

        return (customer, currency);
    }

    // The invoice's rate: the user's own rate when given, otherwise the
    // exchange-rate table's latest rate on or before the invoice date.
    private async Task<(decimal Rate, DateTime RateDate, bool Manual)> ResolveRateAsync(
        DateTime invoiceDate,
        decimal? requestedRate)
    {
        var tableRate = await _exchangeRateRepository
            .GetUsdRateForDateAsync(invoiceDate);

        if (requestedRate is > 0)
        {
            var rate = Math.Round(requestedRate.Value, 6, MidpointRounding.AwayFromZero);
            return tableRate != null && tableRate.Rate == rate
                ? (tableRate.Rate, tableRate.EffectiveDate, false)
                : (rate, invoiceDate, true);
        }

        if (tableRate == null)
            throw new ArgumentException(
                $"No USD exchange rate is available for {invoiceDate:yyyy-MM-dd}. " +
                "Add an exchange-rate record before creating the invoice.");

        return (tableRate.Rate, tableRate.EffectiveDate, false);
    }

    private static string? ProductCurrency(Product product)
    {
        var code = product.Currency?.CurrencyCode.Trim().ToUpperInvariant();
        return code is "USD" or "AFN" ? code : null;
    }

    // Build invoice items. Each line keeps its own currency and price.
    private async Task<List<SalesInvoiceItem>> BuildItemsAsync(
        List<SalesInvoiceItemRequest> lines,
        string invoiceCurrencyCode,
        decimal exchangeRate)
    {
        var invoiceCode = InvoiceLinePricing.NormalizeCurrency(invoiceCurrencyCode);
        var items = new List<SalesInvoiceItem>();

        foreach (var line in lines)
        {
            var product =
                await _productRepository.GetByIdAsync(line.ProductId);

            if (product == null || !product.IsActive)
                throw new ArgumentException(
                    $"Product {line.ProductId} does not exist or is inactive.");

            var productCode = ProductCurrency(product);
            string lineCode;
            decimal unitPrice;

            if (line.CurrencyCode != null)
            {
                lineCode = InvoiceLinePricing.NormalizeCurrency(line.CurrencyCode);
                unitPrice = line.UnitPrice
                    ?? (productCode != null
                        ? InvoiceLinePricing.ConvertPrice(
                            product.SellingPrice, productCode, lineCode, exchangeRate)
                        : throw new ArgumentException(
                            $"Please enter the unit price for '{product.ProductName}'."));
            }
            else if (line.UnitPrice.HasValue)
            {
                // Older clients send the price in the invoice currency.
                lineCode = invoiceCode;
                unitPrice = line.UnitPrice.Value;
            }
            else
            {
                lineCode = productCode ?? throw new ArgumentException(
                    $"Please enter the unit price for '{product.ProductName}'.");
                unitPrice = product.SellingPrice;
            }

            var priced = InvoiceLinePricing.Price(
                line.Quantity, unitPrice, lineCode, invoiceCode, exchangeRate);

            items.Add(new SalesInvoiceItem
            {
                ProductId = product.ProductId,
                Product = product,

                Quantity = line.Quantity,
                UnitPrice = priced.UnitPrice,
                TotalPrice = priced.TotalPrice,

                UnitPriceUsd = priced.UnitPriceUsd,
                UnitPriceAfn = priced.UnitPriceAfn,
                TotalPriceUsd = priced.TotalPriceUsd,
                TotalPriceAfn = priced.TotalPriceAfn,

                LineCurrencyCode = priced.LineCurrencyCode,
                LineUnitPrice = priced.LineUnitPrice,
                LineTotal = priced.LineTotal,
                ExchangeRate = exchangeRate,
                ProductPrice = product.SellingPrice,
                ProductCurrencyCode = productCode
            });
        }

        return items;
    }

    private static (decimal Usd, decimal Afn) ConvertAmounts(
        decimal amount,
        string currencyCode,
        decimal exchangeRate)
        => CurrencyConverter.ConvertToUsdAndAfn(
            amount,
            currencyCode,
            exchangeRate);

    // Save changes and handle concurrency conflicts.
    private async Task SaveAsync()
    {
        try
        {
            await _invoiceRepository.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new BusinessRuleException(
                "The invoice or a product stock was changed by someone else. " +
                "Please reload and try again.");
        }
    }

    // Convert invoice entity into response DTO.
    private static SalesInvoiceResponse ToResponse(SalesInvoice s)
    {
        var remainingAmount = s.TotalAmount - s.PaidAmount;

        var totalUsd = s.TotalAmountUsd;
        var totalAfn = s.TotalAmountAfn;
        var paidUsd = s.PaidAmountUsd;
        var paidAfn = s.PaidAmountAfn;

        if (s.ExchangeRate > 0)
        {
            var currencyCode = s.Currency?.CurrencyCode ?? string.Empty;

            if (totalUsd == 0 && totalAfn == 0)
                (totalUsd, totalAfn) = ConvertAmounts(
                    s.TotalAmount,
                    currencyCode,
                    s.ExchangeRate);

            if (s.PaidAmount > 0 && paidUsd == 0 && paidAfn == 0)
                (paidUsd, paidAfn) = ConvertAmounts(
                    s.PaidAmount,
                    currencyCode,
                    s.ExchangeRate);
        }

        var (remainingUsd, remainingAfn) = InvoiceLinePricing.Remaining(
            totalUsd, totalAfn, paidUsd, paidAfn);

        return new SalesInvoiceResponse
        {
            SalesInvoiceId = s.SalesInvoiceId,
            InvoiceNumber = s.InvoiceNumber,

            CustomerId = s.CustomerId,
            CustomerName = s.Customer?.CustomerName,
            CustomerPhoneNumber = s.Customer?.PhoneNumber,
            CustomerAddress = s.Customer?.Address,

            CurrencyId = s.CurrencyId,
            CurrencyCode = s.Currency?.CurrencyCode,

            InvoiceDate = s.InvoiceDate,

            TotalAmount = s.TotalAmount,
            PaidAmount = s.PaidAmount,
            RemainingAmount = remainingAmount,

            ExchangeRate = s.ExchangeRate,
            ExchangeRateDate = s.ExchangeRateDate,
            ExchangeRateIsManual = s.ExchangeRateIsManual,

            TotalAmountUsd = totalUsd,
            TotalAmountAfn = totalAfn,
            PaidAmountUsd = paidUsd,
            PaidAmountAfn = paidAfn,
            RemainingAmountUsd = remainingUsd,
            RemainingAmountAfn = remainingAfn,

            Status = s.Status.ToString(),
            PaymentStatus = s.PaymentStatus.ToString(),

            Notes = s.Notes,
            CreatedAt = s.CreatedAt,
            UpdatedAt = s.UpdatedAt,

            Items = s.Items.Select(i => new SalesInvoiceItemResponse
            {
                SalesInvoiceItemId = i.SalesInvoiceItemId,
                ProductId = i.ProductId,
                ProductName = i.Product?.ProductName,

                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice,
                TotalPrice = i.TotalPrice,

                UnitPriceUsd = i.UnitPriceUsd,
                UnitPriceAfn = i.UnitPriceAfn,
                TotalPriceUsd = i.TotalPriceUsd,
                TotalPriceAfn = i.TotalPriceAfn,

                // Lines saved before line currencies were in the invoice currency.
                LineCurrencyCode = string.IsNullOrEmpty(i.LineCurrencyCode)
                    ? s.Currency?.CurrencyCode ?? string.Empty
                    : i.LineCurrencyCode,
                LineUnitPrice = string.IsNullOrEmpty(i.LineCurrencyCode)
                    ? i.UnitPrice
                    : i.LineUnitPrice,
                LineTotal = string.IsNullOrEmpty(i.LineCurrencyCode)
                    ? i.TotalPrice
                    : i.LineTotal,
                ExchangeRate = i.ExchangeRate > 0 ? i.ExchangeRate : s.ExchangeRate,
                ProductPrice = i.ProductPrice,
                ProductCurrencyCode = i.ProductCurrencyCode
            }).ToList()
        };
    }
}
