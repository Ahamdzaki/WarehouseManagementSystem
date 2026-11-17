
using Microsoft.EntityFrameworkCore;
using WMS.Core.DTOs;
using WMS.Core.Entities;
using WMS.Core.Enums;
using WMS.Core.Exceptions;
using WMS.Core.Interfaces.Repositories;
using WMS.Core.Interfaces.Services;

namespace WMS.Infrastructure.Services;

public class SalesInvoiceService : ISalesInvoiceService
{
    private readonly ISalesInvoiceRepository _invoiceRepository;
    private readonly ICustomerRepository _customerRepository;
    private readonly ICurrencyRepository _currencyRepository;
    private readonly IProductRepository _productRepository;
    private readonly IStockService _stockService;

    public SalesInvoiceService(
        ISalesInvoiceRepository invoiceRepository,
        ICustomerRepository customerRepository,
        ICurrencyRepository currencyRepository,
        IProductRepository productRepository,
        IStockService stockService)
    {
        _invoiceRepository = invoiceRepository;
        _customerRepository = customerRepository;
        _currencyRepository = currencyRepository;
        _productRepository = productRepository;
        _stockService = stockService;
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

    // Create a new invoice. It starts as Draft and does not affect stock.
    public async Task<SalesInvoiceResponse> CreateAsync(
        CreateSalesInvoiceRequest request)
    {
        var (customer, currency) = await LoadHeaderAsync(
            request.CustomerId,
            request.CurrencyId);

        var items = await BuildItemsAsync(
            request.Items,
            request.CurrencyId);

        var invoice = new SalesInvoice
        {
            SalesInvoiceId = Guid.NewGuid(),
            InvoiceNumber = await _invoiceRepository.GetNextInvoiceNumberAsync(),

            CustomerId = customer.CustomerId,
            Customer = customer,

            CurrencyId = currency.CurrencyId,
            Currency = currency,

            InvoiceDate = (request.InvoiceDate ?? DateTime.UtcNow).Date,
            Notes = request.Notes,

            Status = InvoiceStatus.Draft,

            PaidAmount = 0,
            TotalAmount = items.Sum(i => i.TotalPrice),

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

        var (customer, currency) = await LoadHeaderAsync(
            request.CustomerId,
            request.CurrencyId);

        var items = await BuildItemsAsync(
            request.Items,
            request.CurrencyId);

        invoice.CustomerId = customer.CustomerId;
        invoice.Customer = customer;

        invoice.CurrencyId = currency.CurrencyId;
        invoice.Currency = currency;

        invoice.InvoiceDate =
            (request.InvoiceDate ?? invoice.InvoiceDate).Date;

        invoice.Notes = request.Notes;

        // Replace the old invoice items.
        invoice.Items.Clear();

        foreach (var item in items)
            invoice.Items.Add(item);

        invoice.TotalAmount = items.Sum(i => i.TotalPrice);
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

    // Add payment to a confirmed invoice.
    public async Task<SalesInvoiceResponse?> AddPaymentAsync(
        Guid id,
        AddPaymentRequest request)
    {
        var invoice = await _invoiceRepository.GetByIdAsync(id);

        if (invoice == null)
            return null;

        if (invoice.Status != InvoiceStatus.Confirmed)
            throw new BusinessRuleException(
                "Payments can only be added to a confirmed invoice.");

        var amount = Math.Round(
            request.Amount,
            2,
            MidpointRounding.AwayFromZero);

        var remaining = invoice.TotalAmount - invoice.PaidAmount;

        if (amount > remaining)
            throw new ArgumentException(
                $"The payment is larger than the remaining amount ({remaining}).");

        invoice.PaidAmount += amount;
        invoice.UpdatedAt = DateTime.UtcNow;

        await SaveAsync();

        return ToResponse(invoice);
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

        return (customer, currency);
    }

    // Build invoice items.
    private async Task<List<SalesInvoiceItem>> BuildItemsAsync(
        List<SalesInvoiceItemRequest> lines,
        Guid invoiceCurrencyId)
    {
        var items = new List<SalesInvoiceItem>();

        foreach (var line in lines)
        {
            var product =
                await _productRepository.GetByIdAsync(line.ProductId);

            if (product == null || !product.IsActive)
                throw new ArgumentException(
                    $"Product {line.ProductId} does not exist or is inactive.");

            decimal unitPrice;

            if (line.UnitPrice.HasValue)
            {
                unitPrice = line.UnitPrice.Value;
            }
            else if (product.CurrencyId == invoiceCurrencyId)
            {
                unitPrice = product.SellingPrice;
            }
            else
            {
                throw new ArgumentException(
                    $"Product '{product.ProductName}' is priced in another currency. " +
                    "Please enter the unit price.");
            }

            items.Add(new SalesInvoiceItem
            {
                ProductId = product.ProductId,
                Product = product,

                Quantity = line.Quantity,
                UnitPrice = unitPrice,

                TotalPrice = Math.Round(
                    line.Quantity * unitPrice,
                    2,
                    MidpointRounding.AwayFromZero)
            });
        }

        return items;
    }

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
        var paymentStatus =
            s.PaidAmount <= 0 ? PaymentStatus.Unpaid :
            s.PaidAmount < s.TotalAmount ? PaymentStatus.PartiallyPaid :
            PaymentStatus.Paid;

        return new SalesInvoiceResponse
        {
            SalesInvoiceId = s.SalesInvoiceId,
            InvoiceNumber = s.InvoiceNumber,

            CustomerId = s.CustomerId,
            CustomerName = s.Customer?.CustomerName,

            CurrencyId = s.CurrencyId,
            CurrencyCode = s.Currency?.CurrencyCode,

            InvoiceDate = s.InvoiceDate,

            TotalAmount = s.TotalAmount,
            PaidAmount = s.PaidAmount,
            RemainingAmount = s.TotalAmount - s.PaidAmount,

            Status = s.Status.ToString(),
            PaymentStatus = paymentStatus.ToString(),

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
                TotalPrice = i.TotalPrice
            }).ToList()
        };
    }
}
