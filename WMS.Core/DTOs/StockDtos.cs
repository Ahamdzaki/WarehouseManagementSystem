
using System.ComponentModel.DataAnnotations;

namespace WMS.Core.DTOs;

public class StockInRequest
{
    [Required]
    public Guid ProductId { get; set; }

    [Range(typeof(decimal), "0.001", "999999999999999.999")]
    public decimal Quantity { get; set; }

    [MaxLength(100)]
    public string? Reference { get; set; }

    [MaxLength(500)]
    public string? Note { get; set; }
}

public class StockOutRequest
{
    [Required]
    public Guid ProductId { get; set; }

    [Range(typeof(decimal), "0.001", "999999999999999.999")]
    public decimal Quantity { get; set; }

    [MaxLength(100)]
    public string? Reference { get; set; }

    [MaxLength(500)]
    public string? Note { get; set; }
}

public class StockAdjustmentRequest
{
    [Required]
    public Guid ProductId { get; set; }

    // Positive = increase, negative = decrease.
    public decimal QuantityChange { get; set; }

    [Required]
    [MaxLength(500)]
    public string Note { get; set; } = string.Empty;
}

public class StockMovementResponse
{
    public Guid StockMovementId { get; set; }

    public Guid ProductId { get; set; }
    public string? ProductName { get; set; }

    public string Type { get; set; } = string.Empty;

    public decimal QuantityChange { get; set; }
    public decimal QuantityBefore { get; set; }
    public decimal QuantityAfter { get; set; }

    public string? Reference { get; set; }
    public string? Note { get; set; }

    public DateTime CreatedAt { get; set; }
}

public class StockBalanceResponse
{
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public decimal QuantityInStock { get; set; }
}

public class InventoryExportRow
{
    public string ProductName { get; set; } = string.Empty;
    public string? CategoryName { get; set; }
    public string? UnitName { get; set; }
    public decimal QuantityInStock { get; set; }
    public decimal PurchasePrice { get; set; }
    public decimal SellingPrice { get; set; }
    public string? CurrencyCode { get; set; }
    public bool IsActive { get; set; }
}
