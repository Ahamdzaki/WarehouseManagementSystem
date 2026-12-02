namespace WMS.Infrastructure.Pdf;

// Every Dari text used in printable documents and Excel exports.
public static class PdfLabels
{
    public const string CompanyName = "انیس سلیم";
    public const string SystemName = "سیستم مدیریت گدام";

    // Document titles
    public const string SalesInvoice = "فاکتور فروش";
    public const string PurchaseInvoice = "فاکتور خرید";
    public const string PaymentReceipt = "رسید پرداخت";

    // Header and footer
    public const string DocumentNumber = "شماره فاکتور";
    public const string Date = "تاریخ";
    public const string Page = "صفحه";
    public const string Of = "از";
    public const string PrintedAt = "تاریخ چاپ";

    // Parties
    public const string Customer = "مشتری";
    public const string Supplier = "عرضه‌کننده";
    public const string Phone = "شماره تماس";
    public const string Address = "آدرس";

    // Items
    public const string RowNumber = "ردیف";
    public const string ProductName = "نام محصول";
    public const string Quantity = "تعداد";
    public const string UnitLabel = "واحد";
    public const string UnitPrice = "قیمت واحد";
    public const string LineTotal = "مجموع";

    // Totals
    public const string GrandTotal = "مجموع کل";
    public const string Discount = "تخفیف";
    public const string Paid = "پرداخت شده";
    public const string Remaining = "باقی‌مانده";
    public const string ExchangeRate = "نرخ تبادله";

    // State
    public const string PaymentStatus = "وضعیت پرداخت";
    public const string Status = "وضعیت";

    // Closing
    public const string Notes = "یادداشت";
    public const string Signature = "امضا";
    public const string Stamp = "مهر";

    // Excel sheets
    public const string CustomersSheet = "مشتریان";
    public const string SuppliersSheet = "عرضه‌کنندگان";
    public const string EmployeesSheet = "کارمندان";
    public const string InventorySheet = "موجودی گدام";
    public const string CustomerPaymentsSheet = "پرداخت‌های مشتریان";
    public const string SupplierPaymentsSheet = "پرداخت‌های عرضه‌کنندگان";
    public const string CustomerDebtsSheet = "طلب از مشتریان";
    public const string SupplierDebtsSheet = "بدهی به عرضه‌کنندگان";

    // Excel columns
    public const string Id = "شناسه";
    public const string Name = "نام";
    public const string Position = "وظیفه";
    public const string CreatedBy = "ثبت‌کننده";
    public const string CreatedAt = "تاریخ ثبت";
    public const string Category = "دسته‌بندی";
    public const string InStock = "موجودی";
    public const string PurchasePrice = "قیمت خرید";
    public const string SellingPrice = "قیمت فروش";
    public const string Currency = "ارز";
    public const string ReferenceNumber = "شماره مرجع";
    public const string PaymentCurrency = "ارز پرداخت";
    public const string PaymentAmount = "مبلغ پرداخت";
    public const string InvoiceCurrency = "ارز فاکتور";
    public const string AmountInInvoiceCurrency = "مبلغ به ارز فاکتور";
    public const string Amount = "مبلغ";
    public const string ExchangeRateDate = "تاریخ نرخ تبادله";
    public const string PaymentDate = "تاریخ پرداخت";
    public const string PaymentMethod = "روش پرداخت";
    public const string MovementType = "نوع حرکت";
    public const string Salary = "معاش";
    public const string Month = "ماه";
    public const string ConfirmedInvoices = "فاکتورهای نهایی";
    public const string UnpaidInvoices = "فاکتورهای پرداخت نشده";
    public const string PartiallyPaidInvoices = "فاکتورهای قسمتی پرداخت شده";
    public const string PaidInvoices = "فاکتورهای پرداخت شده";

    // Currencies
    public const string Usd = "دالر";
    public const string Afn = "افغانی";

    private static readonly Dictionary<string, string> Terms =
        new(StringComparer.OrdinalIgnoreCase)
        {
            // Invoice status
            ["Draft"] = "پیش‌نویس",
            ["Confirmed"] = "نهایی",
            ["Cancelled"] = "لغو شده",

            // Payment status
            ["Unpaid"] = "پرداخت نشده",
            ["PartiallyPaid"] = "قسمتی پرداخت شده",
            ["Paid"] = Paid,

            // Active state
            ["Active"] = "فعال",
            ["Inactive"] = "غیرفعال",

            // Payment method
            ["Cash"] = "نقد",
            ["BankTransfer"] = "حوالهٔ بانکی",
            ["Other"] = "دیگر",

            // Stock movement type
            ["OpeningStock"] = "موجودی آغازین",
            ["StockIn"] = "ورود به گدام",
            ["StockOut"] = "خروج از گدام",
            ["Adjustment"] = "تعدیل",
            ["Purchase"] = "خرید",
            ["PurchaseCancelled"] = "لغو خرید",
            ["Sale"] = "فروش",
            ["SaleCancelled"] = "لغو فروش",

            // Currency
            ["USD"] = Usd,
            ["AFN"] = Afn,

            // Units
            ["kg"] = "کیلوگرام",
            ["kilogram"] = "کیلوگرام",
            ["g"] = "گرام",
            ["gram"] = "گرام",
            ["l"] = "لیتر",
            ["liter"] = "لیتر",
            ["m"] = "متر",
            ["meter"] = "متر",
            ["pc"] = "دانه",
            ["pcs"] = "دانه",
            ["piece"] = "دانه",
            ["box"] = "کارتن",
            ["carton"] = "کارتن",
            ["bag"] = "بوری"
        };

    // The one place that turns statuses, currencies and units into Dari.
    // A value without a translation is returned unchanged.
    public static string Translate(string? value)
    {
        var key = value?.Trim() ?? string.Empty;
        return Terms.GetValueOrDefault(key, key);
    }
}
