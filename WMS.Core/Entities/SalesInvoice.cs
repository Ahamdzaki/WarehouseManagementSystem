using System.ComponentModel.DataAnnotations;
using WMS.Core.Enums;

namespace WMS.Core.Entities;

public class SalesInvoice
{
    public Guid SalesInvoiceId { get; set; }

    // Readable number, e.g. INV-000001. Created by the service.
    [Required]
    public string InvoiceNumber { get; set; } = string.Empty;

    public Guid CustomerId { get; set; }
    public Customer? Customer { get; set; }

    // Currency of the whole invoice (item prices are in this currency).
    public Guid CurrencyId { get; set; }
    public Currency? Currency { get; set; }

    public DateTime InvoiceDate { get; set; }

    public decimal TotalAmount { get; set; }

    public decimal PaidAmount { get; set; }

    // Frozen AFN-per-USD rate used by this invoice.
    // Historical invoices do not read the latest exchange-rate table.
    public decimal ExchangeRate { get; set; }

    public DateTime ExchangeRateDate { get; set; }
    // True when the user entered this invoice's rate instead of the
    // exchange-rate table's rate for the invoice date.
    public bool ExchangeRateIsManual { get; set; }

    // Converted totals frozen when the invoice is created or updated.
    public decimal TotalAmountUsd { get; set; }
    public decimal TotalAmountAfn { get; set; }
    public decimal PaidAmountUsd { get; set; }
    public decimal PaidAmountAfn { get; set; }

    public InvoiceStatus Status { get; set; } = InvoiceStatus.Draft;

    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Unpaid;

    [MaxLength(500)]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    // Stops two users from changing the same invoice at the same time.
    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public List<SalesInvoiceItem> Items { get; set; } = new();
    public List<CustomerPayment> CustomerPayments { get; set; } = new();
}