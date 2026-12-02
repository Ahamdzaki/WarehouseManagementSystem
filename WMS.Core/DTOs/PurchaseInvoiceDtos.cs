using System.ComponentModel.DataAnnotations;

namespace WMS.Core.DTOs;

public class PurchaseInvoiceItemRequest
{
    [Required]
    public Guid ProductId { get; set; }

    [Range(typeof(decimal), "0.001", "999999999999999.999")]
    public decimal Quantity { get; set; }

    [Range(typeof(decimal), "0.01", "9999999999999999.99")]
    public decimal UnitPrice { get; set; }

    // USD or AFN. Empty keeps the old meaning: the price is in the invoice
    // currency (or, with no price, the product's own price and currency).
    [RegularExpression("^(?i)(USD|AFN)$")]
    public string? CurrencyCode { get; set; }
}

public class CreatePurchaseInvoiceRequest
{
    [Required]
    public Guid SupplierId { get; set; }

    [Required]
    public Guid CurrencyId { get; set; }

    public DateTime? InvoiceDate { get; set; }

    // Optional. A rate for this invoice instead of the exchange-rate table's
    // rate for the invoice date (1 USD = rate AFN).
    [Range(typeof(decimal), "0.000001", "1000000000")]
    public decimal? ExchangeRate { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }

    [MinLength(1)]
    public List<PurchaseInvoiceItemRequest> Items { get; set; } = new();
}

public class UpdatePurchaseInvoiceRequest : CreatePurchaseInvoiceRequest
{
}

public class PurchaseInvoiceItemResponse
{
    public Guid PurchaseInvoiceItemId { get; set; }
    public Guid ProductId { get; set; }
    public string? ProductName { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }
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

public class PurchaseInvoiceResponse
{
    public Guid PurchaseInvoiceId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;

    public Guid SupplierId { get; set; }
    public string? SupplierName { get; set; }
    public string? SupplierPhoneNumber { get; set; }
    public string? SupplierAddress { get; set; }

    public Guid CurrencyId { get; set; }
    public string? CurrencyCode { get; set; }

    public DateTime InvoiceDate { get; set; }

    public decimal SubTotal { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal RemainingAmount { get; set; }

    public decimal ExchangeRate { get; set; }
    public DateTime ExchangeRateDate { get; set; }
    public bool ExchangeRateIsManual { get; set; }

    public decimal TotalAmountUsd { get; set; }
    public decimal TotalAmountAfn { get; set; }
    public decimal PaidAmountUsd { get; set; }
    public decimal PaidAmountAfn { get; set; }
    public decimal RemainingAmountUsd { get; set; }
    public decimal RemainingAmountAfn { get; set; }

    public string Status { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public List<PurchaseInvoiceItemResponse> Items { get; set; } = new();
}
