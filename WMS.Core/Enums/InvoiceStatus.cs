namespace WMS.Core.Enums;

public enum InvoiceStatus
{
    Draft = 0,
    Confirmed = 1,
    Cancelled = 2
}

public enum PaymentStatus
{
    Unpaid = 0,
    PartiallyPaid = 1,
    Paid = 2
}