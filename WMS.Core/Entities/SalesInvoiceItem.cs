
using System.ComponentModel.DataAnnotations;

namespace WMS.Core.Entities
{
    public class SalesInvoiceItem
    {
        // Unique ID for each invoice item
        public Guid SalesInvoiceItemId { get; set; }

        // ID of the invoice this item belongs to
        public Guid SalesInvoiceId { get; set; }

        // ID of the product being sold
        public Guid ProductId { get; set; }

        // Quantity of the product sold
        public decimal Quantity { get; set; }

        // Selling price of one unit at the time of sale
        public decimal UnitPrice { get; set; }

        // Total price (Quantity * UnitPrice)
        public decimal TotalPrice { get; set; }
        // The invoice this item belongs to
        public SalesInvoice? SalesInvoice { get; set; }

        // The product being sold
        public Product? Product { get; set; }
    }
}
