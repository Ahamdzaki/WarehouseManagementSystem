using System.ComponentModel.DataAnnotations;

namespace WMS.Core.DTOs;

public class SalesInvoiceItemRequest
{
    public Guid ProductId { get; set; }

    [Range(0.001, 1000000000)]
    public decimal Quantity { get; set; }

    // Optional. If empty, the product's selling price is used, but only when the
    // product is priced in the same currency as the invoice.
    [Range(0, 1000000000)]
    public decimal? UnitPrice { get; set; }

    // USD or AFN. Empty keeps the old meaning: the price is in the invoice
    // currency (or, with no price, the product's own price and currency).
    [RegularExpression("^(?i)(USD|AFN)$")]
    public string? CurrencyCode { get; set; }
}

public class CreateSalesInvoiceRequest
{
    public Guid CustomerId { get; set; }
    public Guid CurrencyId { get; set; }

    // Optional. If empty, today is used.
    public DateTime? InvoiceDate { get; set; }

    // Optional. A rate for this invoice instead of the exchange-rate table's
    // rate for the invoice date (1 USD = rate AFN).
    [Range(typeof(decimal), "0.000001", "1000000000")]
    public decimal? ExchangeRate { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }

    [MinLength(1)]
    public List<SalesInvoiceItemRequest> Items { get; set; } = new();
}

// Editing a draft sends the complete invoice again, so it has the same fields.
public class UpdateSalesInvoiceRequest : CreateSalesInvoiceRequest
{
}

public class AddPaymentRequest
{
    [Range(0.01, 1000000000)]
    public decimal Amount { get; set; }

    [Required]
    public Guid CurrencyId { get; set; }
}

public class SalesInvoiceItemResponse
{
    public Guid SalesInvoiceItemId { get; set; }
    public Guid ProductId { get; set; }
    public string? ProductName { get; set; }
    public decimal Quantity { get; set; }

    // Selected invoice-currency values.
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }

    // Historical USD and AFN values.
    public decimal UnitPriceUsd { get; set; }
    public decimal UnitPriceAfn { get; set; }
    public decimal TotalPriceUsd { get; set; }
    public decimal TotalPriceAfn { get; set; }

    public string LineCurrencyCode { get; set; } = string.Empty;
    public decimal LineUnitPrice { get; set; }
    public decimal LineTotal { get; set; }
    public decimal ExchangeRate { get; set; }
    public decimal? ProductPrice { get; set; }
    public string? ProductCurrencyCode { get; set; }
}

public class SalesInvoiceResponse
{
    public Guid SalesInvoiceId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;

    public Guid CustomerId { get; set; }
    public string? CustomerName { get; set; }
    public string? CustomerPhoneNumber { get; set; }
    public string? CustomerAddress { get; set; }

    public Guid CurrencyId { get; set; }
    public string? CurrencyCode { get; set; }

    public DateTime InvoiceDate { get; set; }

    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal RemainingAmount { get; set; }

    // Exchange rate frozen on the invoice: 1 USD = this many AFN.
    public decimal ExchangeRate { get; set; }
    public DateTime ExchangeRateDate { get; set; }
    public bool ExchangeRateIsManual { get; set; }

    // Historical amounts in both currencies.
    public decimal TotalAmountUsd { get; set; }
    public decimal TotalAmountAfn { get; set; }
    public decimal PaidAmountUsd { get; set; }
    public decimal PaidAmountAfn { get; set; }
    public decimal RemainingAmountUsd { get; set; }
    public decimal RemainingAmountAfn { get; set; }

    public string Status { get; set; } = string.Empty;          // Draft, Confirmed, Cancelled
    public string PaymentStatus { get; set; } = string.Empty;   // Unpaid, PartiallyPaid, Paid

    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public List<SalesInvoiceItemResponse> Items { get; set; } = new();
}