using System.ComponentModel.DataAnnotations;

namespace WMS.Core.DTOs;

public class CreateProductRequest
{
    [Required]
    public string ProductName { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    public Guid CategoryId { get; set; }
    public Guid UnitId { get; set; }
    public Guid CurrencyId { get; set; }

    [Range(0, 1000000000)]
    public decimal PurchasePrice { get; set; }

    [Range(0, 1000000000)]
    public decimal SellingPrice { get; set; }

    // Stock the product starts with. Later changes go through invoices.
    [Range(0, 1000000000)]
    public decimal OpeningStock { get; set; }
}

// Stock is excluded: it must be changed through stock operations.
public class UpdateProductRequest
{
    [Required]
    public string ProductName { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    public Guid CategoryId { get; set; }
    public Guid UnitId { get; set; }
    public Guid CurrencyId { get; set; }

    [Range(0, 1000000000)]
    public decimal PurchasePrice { get; set; }

    [Range(0, 1000000000)]
    public decimal SellingPrice { get; set; }

    public bool IsActive { get; set; }
}

public class ProductResponse
{
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? Description { get; set; }

    public Guid CategoryId { get; set; }
    public string? CategoryName { get; set; }

    public Guid UnitId { get; set; }
    public string? UnitName { get; set; }

    public Guid CurrencyId { get; set; }
    public string? CurrencyCode { get; set; }

    public decimal PurchasePrice { get; set; }
    public decimal SellingPrice { get; set; }
    public decimal QuantityInStock { get; set; }

    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}