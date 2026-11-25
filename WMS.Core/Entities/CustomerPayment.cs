using System.ComponentModel.DataAnnotations;

namespace WMS.Core.Entities;

public class CustomerPayment
{
    public Guid CustomerPaymentId { get; set; }

    public Guid SalesInvoiceId { get; set; }
    public SalesInvoice? SalesInvoice { get; set; }

    public Guid CurrencyId { get; set; }
    public Currency? Currency { get; set; }

    public decimal Amount { get; set; }
    public decimal ExchangeRate { get; set; }
    public DateTime ExchangeRateDate { get; set; }
    public decimal AmountUsd { get; set; }
    public decimal AmountAfn { get; set; }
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
