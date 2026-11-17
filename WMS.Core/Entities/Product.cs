using System.ComponentModel.DataAnnotations;

namespace WMS.Core.Entities;

public class Product
{
    public Guid ProductId { get; set; }

    [Required, MaxLength(200)]
    public string ProductName { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    // Category relationship.
    public Guid CategoryId { get; set; }
    public Category? Category { get; set; }

    // Unit relationship.
    public Guid UnitId { get; set; }
    public Unit? Unit { get; set; }

    // Currency relationship.
    public Guid CurrencyId { get; set; }
    public Currency? Currency { get; set; }

    // Product prices in the selected currency.
    public decimal PurchasePrice { get; set; }

    public decimal SellingPrice { get; set; }

    // Current stock. Changed only by invoices and stock operations, never by a PUT.
    public decimal QuantityInStock { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
    
    // Stops two invoices from selling the same last items at the same time.
    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    
    // All invoice items containing this product
    public List<SalesInvoiceItem> SalesInvoiceItems { get; set; } = new();
}