using System.ComponentModel.DataAnnotations;

namespace WMS.Core.Entities;

public class SupplierPayment
{
    public Guid SupplierPaymentId { get; set; }

    public Guid PurchaseInvoiceId { get; set; }
    public PurchaseInvoice? PurchaseInvoice { get; set; }

    public Guid SupplierId { get; set; }
    public Supplier? Supplier { get; set; }

    public Guid CurrencyId { get; set; }
    public Currency? Currency { get; set; }

    // Original payment amount, expressed in the selected payment currency.
    public decimal Amount { get; set; }

    // Frozen AFN-per-USD rate used on the payment date.
    public decimal ExchangeRate { get; set; }
    public DateTime ExchangeRateDate { get; set; }

    public decimal AmountUsd { get; set; }
    public decimal AmountAfn { get; set; }

    // Converted amount applied to the purchase invoice's own currency balance.
    public decimal AmountInInvoiceCurrency { get; set; }

    public DateTime PaymentDate { get; set; }

    [Required, MaxLength(30)]
    public string PaymentMethod { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? ReferenceNumber { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }
}
