using System.ComponentModel.DataAnnotations;

namespace WMS.Core.DTOs;

public class CreateSupplierPaymentRequest
{
    [Required]
    public Guid SupplierId { get; set; }

    [Required]
    public Guid PurchaseInvoiceId { get; set; }

    [Required]
    public Guid CurrencyId { get; set; }

    [Range(typeof(decimal), "0.01", "9999999999999999.99")]
    public decimal Amount { get; set; }

    public DateTime PaymentDate { get; set; }

    [Required, MaxLength(30)]
    public string PaymentMethod { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? ReferenceNumber { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }
}

public class SupplierPaymentResponse
{
    public Guid SupplierPaymentId { get; set; }
    public Guid PurchaseInvoiceId { get; set; }
    public string? InvoiceNumber { get; set; }
    public Guid SupplierId { get; set; }
    public string? SupplierName { get; set; }
    public Guid CurrencyId { get; set; }
    public string? CurrencyCode { get; set; }

    public decimal Amount { get; set; }
    public decimal ExchangeRate { get; set; }
    public DateTime ExchangeRateDate { get; set; }
    public decimal AmountUsd { get; set; }
    public decimal AmountAfn { get; set; }
    public string? InvoiceCurrencyCode { get; set; }
    public decimal AmountInInvoiceCurrency { get; set; }

    public DateTime PaymentDate { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public string? ReferenceNumber { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class SupplierPaymentExportRow
{
    public string? ReferenceNumber { get; set; }
    public string? InvoiceNumber { get; set; }
    public string? SupplierName { get; set; }
    public string? CurrencyCode { get; set; }
    public decimal Amount { get; set; }
    public string? InvoiceCurrencyCode { get; set; }
    public decimal AmountInInvoiceCurrency { get; set; }
    public decimal AmountUsd { get; set; }
    public decimal AmountAfn { get; set; }
    public decimal ExchangeRate { get; set; }
    public DateTime ExchangeRateDate { get; set; }
    public DateTime PaymentDate { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public string? Notes { get; set; }
}

public class SupplierDebtSummaryResponse
{
    public Guid SupplierId { get; set; }
    public string SupplierName { get; set; } = string.Empty;

    public int ConfirmedInvoiceCount { get; set; }
    public decimal TotalInvoiceAmountUsd { get; set; }
    public decimal TotalInvoiceAmountAfn { get; set; }
    public decimal TotalPaidAmountUsd { get; set; }
    public decimal TotalPaidAmountAfn { get; set; }
    public decimal TotalRemainingDebtUsd { get; set; }
    public decimal TotalRemainingDebtAfn { get; set; }

    public int UnpaidInvoiceCount { get; set; }
    public int PartiallyPaidInvoiceCount { get; set; }
    public int FullyPaidInvoiceCount { get; set; }
}

public class SupplierDebtInvoiceResponse
{
    public Guid PurchaseInvoiceId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public Guid SupplierId { get; set; }
    public DateTime InvoiceDate { get; set; }

    public Guid CurrencyId { get; set; }
    public string? CurrencyCode { get; set; }

    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal RemainingAmount { get; set; }

    public decimal TotalAmountUsd { get; set; }
    public decimal TotalAmountAfn { get; set; }
    public decimal PaidAmountUsd { get; set; }
    public decimal PaidAmountAfn { get; set; }
    public decimal RemainingAmountUsd { get; set; }
    public decimal RemainingAmountAfn { get; set; }

    public string PaymentStatus { get; set; } = string.Empty;
    public string InvoiceStatus { get; set; } = string.Empty;
}
