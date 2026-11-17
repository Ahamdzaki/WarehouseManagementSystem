
using System.ComponentModel.DataAnnotations;
using WMS.Core.Enums;

namespace WMS.Core.Entities;

public class StockMovement
{
    public Guid StockMovementId { get; set; }

    public Guid ProductId { get; set; }
    public Product? Product { get; set; }

    public StockMovementType Type { get; set; }

    // Positive = stock increased, negative = stock decreased.
    public decimal QuantityChange { get; set; }

    public decimal QuantityBefore { get; set; }

    public decimal QuantityAfter { get; set; }

    [MaxLength(100)]
    public string? Reference { get; set; }

    [MaxLength(500)]
    public string? Note { get; set; }

    public DateTime CreatedAt { get; set; }
}
