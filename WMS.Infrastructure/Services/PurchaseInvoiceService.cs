using Microsoft.Data.SqlClient;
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

public class PurchaseInvoiceService : IPurchaseInvoiceService
{
    private readonly IPurchaseInvoiceRepository _invoiceRepository;
    private readonly ISupplierRepository _supplierRepository;
    private readonly ICurrencyRepository _currencyRepository;
    private readonly IExchangeRateRepository _exchangeRateRepository;
    private readonly IProductRepository _productRepository;
    private readonly IStockService _stockService;

    public PurchaseInvoiceService(
        IPurchaseInvoiceRepository invoiceRepository,
        ISupplierRepository supplierRepository,
        ICurrencyRepository currencyRepository,
        IExchangeRateRepository exchangeRateRepository,
        IProductRepository productRepository,
        IStockService stockService)
    {
        _invoiceRepository = invoiceRepository;
        _supplierRepository = supplierRepository;
        _currencyRepository = currencyRepository;
        _exchangeRateRepository = exchangeRateRepository;
        _productRepository = productRepository;
        _stockService = stockService;
    }

    public async Task<List<PurchaseInvoiceResponse>> GetAllAsync(
        Guid? supplierId,
        PurchaseInvoiceStatus? status,
        DateTime? fromDate,
        DateTime? toDate)
    {
        if (fromDate.HasValue && toDate.HasValue &&
            fromDate.Value.Date > toDate.Value.Date)
        {
            throw new ArgumentException(
                "The start date cannot be later than the end date.");
        }

        var invoices = await _invoiceRepository.GetAllAsync(
            supplierId,
            status,
            fromDate,
            toDate);

        return invoices.Select(ToResponse).ToList();
    }

    public async Task<PurchaseInvoiceResponse?> GetByIdAsync(Guid id)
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
            PdfLabels.PurchaseInvoice,
            invoice.InvoiceNumber,
            invoice.InvoiceDate,
            new PdfParty(
                PdfLabels.Supplier,
                invoice.SupplierName ?? string.Empty,
                invoice.SupplierPhoneNumber,
                invoice.SupplierAddress),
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

    public async Task<List<PurchaseInvoiceItemResponse>?> GetItemsAsync(Guid id)
    {
        var invoice = await _invoiceRepository.GetByIdAsync(id);

        return invoice?.Items
            .Select(item => ToItemResponse(item, invoice))
            .ToList();
    }

    public async Task<PurchaseInvoiceResponse> CreateAsync(
        CreatePurchaseInvoiceRequest request)
    {
        ValidateItems(request.Items);

        var invoiceDate = (request.InvoiceDate ?? KabulClock.Today).Date;
        KabulClock.EnsureNotFuture(invoiceDate, "Invoice date");
        var (supplier, currency) = await LoadHeaderAsync(
            request.SupplierId,
            request.CurrencyId);
        var (rate, rateDate, manualRate) =
            await ResolveRateAsync(invoiceDate, request.ExchangeRate);

        var items = await BuildItemsAsync(
            request.Items,
            currency.CurrencyCode,
            rate);
        var subtotal = items.Sum(item => item.TotalPrice);
        var (totalUsd, totalAfn) = InvoiceLinePricing.SumTotals(
            items.Select(item => (item.TotalPriceUsd, item.TotalPriceAfn)));

        var invoice = new PurchaseInvoice
        {
            PurchaseInvoiceId = Guid.NewGuid(),
            InvoiceNumber = await _invoiceRepository.GetNextInvoiceNumberAsync(),
            SupplierId = supplier.SupplierId,
            Supplier = supplier,
            CurrencyId = currency.CurrencyId,
            Currency = currency,
            InvoiceDate = invoiceDate,
            SubTotal = subtotal,
            TotalAmount = subtotal,
            PaidAmount = 0,
            ExchangeRate = rate,
            ExchangeRateDate = rateDate,
            ExchangeRateIsManual = manualRate,
            TotalAmountUsd = totalUsd,
            TotalAmountAfn = totalAfn,
            PaidAmountUsd = 0,
            PaidAmountAfn = 0,
            Status = PurchaseInvoiceStatus.Draft,
            PaymentStatus = PaymentStatus.Unpaid,
            Notes = request.Notes?.Trim(),
            CreatedAt = DateTime.UtcNow,
            Items = items
        };

        await _invoiceRepository.AddAsync(invoice);
        await SaveAsync();

        return ToResponse(invoice);
    }

    public async Task<PurchaseInvoiceResponse?> UpdateAsync(
        Guid id,
        UpdatePurchaseInvoiceRequest request)
    {
        var invoice = await _invoiceRepository.GetByIdAsync(id);

        if (invoice == null)
            return null;

        if (invoice.Status != PurchaseInvoiceStatus.Draft)
            throw new BusinessRuleException(
                "Only a draft purchase invoice can be updated.");

        ValidateItems(request.Items);

        var invoiceDate = (request.InvoiceDate ?? invoice.InvoiceDate).Date;
        KabulClock.EnsureNotFuture(invoiceDate, "Invoice date");
        var (supplier, currency) = await LoadHeaderAsync(
            request.SupplierId,
            request.CurrencyId);
        var (rate, rateDate, manualRate) =
            await ResolveRateAsync(invoiceDate, request.ExchangeRate);

        var items = await BuildItemsAsync(
            request.Items,
            currency.CurrencyCode,
            rate);
        var subtotal = items.Sum(item => item.TotalPrice);
        var (totalUsd, totalAfn) = InvoiceLinePricing.SumTotals(
            items.Select(item => (item.TotalPriceUsd, item.TotalPriceAfn)));

        invoice.SupplierId = supplier.SupplierId;
        invoice.Supplier = supplier;
        invoice.CurrencyId = currency.CurrencyId;
        invoice.Currency = currency;
        invoice.InvoiceDate = invoiceDate;
        invoice.SubTotal = subtotal;
        invoice.TotalAmount = subtotal;
        invoice.ExchangeRate = rate;
        invoice.ExchangeRateDate = rateDate;
        invoice.ExchangeRateIsManual = manualRate;
        invoice.TotalAmountUsd = totalUsd;
        invoice.TotalAmountAfn = totalAfn;
        invoice.Notes = request.Notes?.Trim();
        invoice.UpdatedAt = DateTime.UtcNow;

        _invoiceRepository.RemoveItems(invoice.Items.ToList());
        invoice.Items.Clear();
        foreach (var item in items)
            invoice.Items.Add(item);

        await SaveAsync();
        return ToResponse(invoice);
    }

    public async Task<PurchaseInvoiceResponse?> ConfirmAsync(Guid id)
    {
        var invoice = await _invoiceRepository.GetByIdAsync(id);

        if (invoice == null)
            return null;

        if (invoice.Status != PurchaseInvoiceStatus.Draft)
            throw new BusinessRuleException(
                "Only a draft purchase invoice can be confirmed.");

        if (invoice.Items.Count == 0)
            throw new BusinessRuleException(
                "The purchase invoice has no items.");

        if (invoice.Supplier == null || !invoice.Supplier.IsActive)
            throw new BusinessRuleException(
                "The supplier is missing or inactive.");

        var groupedItems = invoice.Items
            .GroupBy(item => item.ProductId)
            .Select(group => new
            {
                Product = group.First().Product,
                Quantity = group.Sum(item => item.Quantity)
            })
            .ToList();

        foreach (var line in groupedItems)
        {
            if (line.Product == null)
                throw new BusinessRuleException(
                    "A product on the purchase invoice no longer exists.");

            if (!line.Product.IsActive)
                throw new BusinessRuleException(
                    $"Product '{line.Product.ProductName}' is inactive.");
        }

        foreach (var line in groupedItems)
        {
            await _stockService.RecordMovementAsync(
                line.Product!,
                StockMovementType.Purchase,
                line.Quantity,
                invoice.InvoiceNumber,
                "Stock increased after purchase invoice confirmation.");
        }

        invoice.Status = PurchaseInvoiceStatus.Confirmed;
        invoice.UpdatedAt = DateTime.UtcNow;

        await SaveAsync();
        return ToResponse(invoice);
    }

    public async Task<PurchaseInvoiceResponse?> CancelAsync(Guid id)
    {
        var invoice = await _invoiceRepository.GetByIdAsync(id);

        if (invoice == null)
            return null;

        if (invoice.Status == PurchaseInvoiceStatus.Cancelled)
            throw new BusinessRuleException(
                "The purchase invoice is already cancelled.");

        if (invoice.Status == PurchaseInvoiceStatus.Confirmed)
        {
            if (invoice.PaidAmount > 0)
                throw new BusinessRuleException(
                    "This purchase invoice has supplier payments. " +
                    "Record a refund or correction before cancelling it.");

            var groupedItems = invoice.Items
                .GroupBy(item => item.ProductId)
                .Select(group => new
                {
                    Product = group.First().Product,
                    Quantity = group.Sum(item => item.Quantity)
                })
                .ToList();

            foreach (var line in groupedItems)
            {
                if (line.Product == null)
                    throw new BusinessRuleException(
                        "A product on the purchase invoice no longer exists.");

                if (line.Product.QuantityInStock < line.Quantity)
                {
                    throw new BusinessRuleException(
                        $"Cannot cancel the purchase invoice because stock for " +
                        $"'{line.Product.ProductName}' is insufficient to reverse " +
                        $"the purchased quantity. Available: " +
                        $"{line.Product.QuantityInStock}, required: {line.Quantity}.");
                }
            }

            foreach (var line in groupedItems)
            {
                await _stockService.RecordMovementAsync(
                    line.Product!,
                    StockMovementType.PurchaseCancelled,
                    -line.Quantity,
                    invoice.InvoiceNumber,
                    "Stock reduced after purchase invoice cancellation.");
            }
        }
        else if (invoice.Status != PurchaseInvoiceStatus.Draft)
        {
            throw new BusinessRuleException(
                "This purchase invoice cannot be cancelled in its current status.");
        }

        invoice.Status = PurchaseInvoiceStatus.Cancelled;
        invoice.UpdatedAt = DateTime.UtcNow;

        await SaveAsync();
        return ToResponse(invoice);
    }

    private async Task<(Supplier Supplier, Currency Currency)> LoadHeaderAsync(
        Guid supplierId,
        Guid currencyId)
    {
        var supplier = await _supplierRepository.GetByIdAsync(supplierId);

        if (supplier == null || !supplier.IsActive)
            throw new ArgumentException(
                "Supplier does not exist or is inactive.");

        var currency = await _currencyRepository.GetByIdAsync(currencyId);

        if (currency == null || !currency.IsActive)
            throw new ArgumentException(
                "Currency does not exist or is inactive.");

        var code = currency.CurrencyCode.Trim().ToUpperInvariant();

        if (code != "USD" && code != "AFN")
            throw new ArgumentException(
                "Purchase invoices support only USD or AFN currency.");

        return (supplier, currency);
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

    private async Task<List<PurchaseInvoiceItem>> BuildItemsAsync(
        List<PurchaseInvoiceItemRequest> requests,
        string invoiceCurrencyCode,
        decimal exchangeRate)
    {
        var items = new List<PurchaseInvoiceItem>();

        foreach (var request in requests)
        {
            var product = await _productRepository.GetByIdAsync(request.ProductId);

            if (product == null)
                throw new ArgumentException(
                    $"Product {request.ProductId} does not exist.");

            if (!product.IsActive)
                throw new ArgumentException(
                    $"Product '{product.ProductName}' is inactive.");

            // Without a currency, the price is in the invoice currency, as
            // older clients send it.
            var priced = InvoiceLinePricing.Price(
                request.Quantity,
                request.UnitPrice,
                request.CurrencyCode ?? invoiceCurrencyCode,
                invoiceCurrencyCode,
                exchangeRate);

            items.Add(new PurchaseInvoiceItem
            {
                ProductId = product.ProductId,
                Product = product,
                Quantity = request.Quantity,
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
                ProductPrice = product.PurchasePrice,
                ProductCurrencyCode = ProductCurrency(product)
            });
        }

        return items;
    }

    private static void ValidateItems(List<PurchaseInvoiceItemRequest>? items)
    {
        if (items == null || items.Count == 0)
            throw new ArgumentException(
                "A purchase invoice must contain at least one item.");

        foreach (var item in items)
        {
            if (item.Quantity <= 0)
                throw new ArgumentException(
                    "Product quantity must be greater than zero.");

            if (item.UnitPrice <= 0)
                throw new ArgumentException(
                    "Product unit price must be greater than zero.");
        }
    }

    private static (decimal Usd, decimal Afn) ConvertAmount(
        decimal amount,
        string currencyCode,
        decimal rate)
        => CurrencyConverter.ConvertToUsdAndAfn(
            amount,
            currencyCode,
            rate);

    private async Task SaveAsync()
    {
        try
        {
            await _invoiceRepository.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new BusinessRuleException(
                "The invoice or product stock changed concurrently. " +
                "Reload and try again.");
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw new BusinessRuleException(
                "A purchase invoice number conflict occurred. " +
                "Please retry the request.");
        }
    }

    private static PurchaseInvoiceResponse ToResponse(PurchaseInvoice invoice)
    {
        var (remainingUsd, remainingAfn) = InvoiceLinePricing.Remaining(
            invoice.TotalAmountUsd,
            invoice.TotalAmountAfn,
            invoice.PaidAmountUsd,
            invoice.PaidAmountAfn);

        return new PurchaseInvoiceResponse
        {
            PurchaseInvoiceId = invoice.PurchaseInvoiceId,
            InvoiceNumber = invoice.InvoiceNumber,
            SupplierId = invoice.SupplierId,
            SupplierName = invoice.Supplier?.SupplierName,
            SupplierPhoneNumber = invoice.Supplier?.PhoneNumber,
            SupplierAddress = invoice.Supplier?.Address,
            CurrencyId = invoice.CurrencyId,
            CurrencyCode = invoice.Currency?.CurrencyCode,
            InvoiceDate = invoice.InvoiceDate,
            SubTotal = invoice.SubTotal,
            TotalAmount = invoice.TotalAmount,
            PaidAmount = invoice.PaidAmount,
            RemainingAmount = invoice.RemainingAmount,
            ExchangeRate = invoice.ExchangeRate,
            ExchangeRateDate = invoice.ExchangeRateDate,
            ExchangeRateIsManual = invoice.ExchangeRateIsManual,
            TotalAmountUsd = invoice.TotalAmountUsd,
            TotalAmountAfn = invoice.TotalAmountAfn,
            PaidAmountUsd = invoice.PaidAmountUsd,
            PaidAmountAfn = invoice.PaidAmountAfn,
            RemainingAmountUsd = remainingUsd,
            RemainingAmountAfn = remainingAfn,
            Status = invoice.Status.ToString(),
            PaymentStatus = invoice.PaymentStatus.ToString(),
            Notes = invoice.Notes,
            CreatedAt = invoice.CreatedAt,
            UpdatedAt = invoice.UpdatedAt,
            Items = invoice.Items.Select(item => ToItemResponse(item, invoice)).ToList()
        };
    }

    private static PurchaseInvoiceItemResponse ToItemResponse(
        PurchaseInvoiceItem item,
        PurchaseInvoice invoice)
    {
        // Lines saved before line currencies were in the invoice currency.
        var legacy = string.IsNullOrEmpty(item.LineCurrencyCode);

        return new PurchaseInvoiceItemResponse
        {
            PurchaseInvoiceItemId = item.PurchaseInvoiceItemId,
            ProductId = item.ProductId,
            ProductName = item.Product?.ProductName,
            Quantity = item.Quantity,
            UnitPrice = item.UnitPrice,
            TotalPrice = item.TotalPrice,
            UnitPriceUsd = item.UnitPriceUsd,
            UnitPriceAfn = item.UnitPriceAfn,
            TotalPriceUsd = item.TotalPriceUsd,
            TotalPriceAfn = item.TotalPriceAfn,
            LineCurrencyCode = legacy
                ? invoice.Currency?.CurrencyCode ?? string.Empty
                : item.LineCurrencyCode,
            LineUnitPrice = legacy ? item.UnitPrice : item.LineUnitPrice,
            LineTotal = legacy ? item.TotalPrice : item.LineTotal,
            ExchangeRate = item.ExchangeRate > 0 ? item.ExchangeRate : invoice.ExchangeRate,
            ProductPrice = item.ProductPrice,
            ProductCurrencyCode = item.ProductCurrencyCode
        };
    }
}
