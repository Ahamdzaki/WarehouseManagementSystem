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
}
