using System.ComponentModel.DataAnnotations;

namespace WMS.Core.Entities;

public class PurchaseInvoiceItem
{
    public Guid PurchaseInvoiceItemId { get; set; }

    public Guid PurchaseInvoiceId { get; set; }
    public PurchaseInvoice? PurchaseInvoice { get; set; }

    public Guid ProductId { get; set; }
    public Product? Product { get; set; }

    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }

    public decimal UnitPriceUsd { get; set; }
    public decimal UnitPriceAfn { get; set; }
    public decimal TotalPriceUsd { get; set; }
    public decimal TotalPriceAfn { get; set; }

    // The line as entered: its own currency (USD or AFN), unit price and total.
    // UnitPrice and TotalPrice above are the same line in the invoice currency.
    [MaxLength(3)]
    public string LineCurrencyCode { get; set; } = string.Empty;
    public decimal LineUnitPrice { get; set; }
    public decimal LineTotal { get; set; }

    // The 1 USD = rate AFN used for this line (the invoice rate).
    public decimal ExchangeRate { get; set; }

    // The product's own price and currency when the line was saved.
    public decimal? ProductPrice { get; set; }
    [MaxLength(3)]
    public string? ProductCurrencyCode { get; set; }
}
