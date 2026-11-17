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
}

public class CreateSalesInvoiceRequest
{
    public Guid CustomerId { get; set; }
    public Guid CurrencyId { get; set; }

    // Optional. If empty, today is used.
    public DateTime? InvoiceDate { get; set; }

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
}

public class SalesInvoiceItemResponse
{
    public Guid SalesInvoiceItemId { get; set; }
    public Guid ProductId { get; set; }
    public string? ProductName { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }
}

public class SalesInvoiceResponse
{
    public Guid SalesInvoiceId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;

    public Guid CustomerId { get; set; }
    public string? CustomerName { get; set; }

    public Guid CurrencyId { get; set; }
    public string? CurrencyCode { get; set; }

    public DateTime InvoiceDate { get; set; }

    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal RemainingAmount { get; set; }

    public string Status { get; set; } = string.Empty;          // Draft, Confirmed, Cancelled
    public string PaymentStatus { get; set; } = string.Empty;   // Unpaid, PartiallyPaid, Paid

    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public List<SalesInvoiceItemResponse> Items { get; set; } = new();
}