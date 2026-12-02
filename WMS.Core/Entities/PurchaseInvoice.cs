using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using WMS.Core.Enums;

namespace WMS.Core.Entities;

public class PurchaseInvoice
{
    public Guid PurchaseInvoiceId { get; set; }

    [Required, MaxLength(20)]
    public string InvoiceNumber { get; set; } = string.Empty;

    public Guid SupplierId { get; set; }
    public Supplier? Supplier { get; set; }

    public Guid CurrencyId { get; set; }
    public Currency? Currency { get; set; }

    public DateTime InvoiceDate { get; set; }

    public decimal SubTotal { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }

    [NotMapped]
    public decimal RemainingAmount => TotalAmount - PaidAmount;

    // Frozen AFN-per-USD rate for this invoice.
    public decimal ExchangeRate { get; set; }
    public DateTime ExchangeRateDate { get; set; }
    // True when the user entered this invoice's rate instead of the
    // exchange-rate table's rate for the invoice date.
    public bool ExchangeRateIsManual { get; set; }

    public decimal TotalAmountUsd { get; set; }
    public decimal TotalAmountAfn { get; set; }
    public decimal PaidAmountUsd { get; set; }
    public decimal PaidAmountAfn { get; set; }

    public PurchaseInvoiceStatus Status { get; set; } = PurchaseInvoiceStatus.Draft;

    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Unpaid;

    [MaxLength(500)]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public List<PurchaseInvoiceItem> Items { get; set; } = new();

    public List<SupplierPayment> SupplierPayments { get; set; } = new();
}
