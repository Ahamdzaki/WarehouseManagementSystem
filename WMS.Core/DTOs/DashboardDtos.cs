namespace WMS.Core.DTOs;

public class DashboardResponse
{
    public DateTime BusinessDate { get; set; }
    public string TimeZone { get; set; } = string.Empty;
    public DashboardInvoiceSummary Sales { get; set; } = new();
    public DashboardInvoiceSummary Purchases { get; set; } = new();
    public DashboardDebtSummary CustomerDebts { get; set; } = new();
    public DashboardDebtSummary SupplierDebts { get; set; } = new();
    public DashboardInventorySummary Inventory { get; set; } = new();
    public DashboardEmployeeSummary Employees { get; set; } = new();
    public List<DashboardActivityResponse> RecentActivities { get; set; } = new();
}

public class DashboardInvoiceSummary
{
    public int InvoiceCount { get; set; }
    public decimal TotalAmountUsd { get; set; }
    public decimal TotalAmountAfn { get; set; }
}

public class DashboardDebtSummary
{
    public decimal OutstandingUsd { get; set; }
    public decimal OutstandingAfn { get; set; }
    public int EntitiesWithOutstandingDebt { get; set; }
}

public class DashboardInventorySummary
{
    public int ActiveProducts { get; set; }
    public int ProductsInStock { get; set; }
    public int ProductsWithZeroStock { get; set; }
}

public class DashboardEmployeeSummary
{
    public int ActiveEmployees { get; set; }
    public int InactiveEmployees { get; set; }
}

public class DashboardActivityResponse
{
    public string ActivityType { get; set; } = string.Empty;
    public string? Reference { get; set; }
    public string? CounterpartyName { get; set; }
    public decimal Amount { get; set; }
    public string? CurrencyCode { get; set; }
    public decimal AmountUsd { get; set; }
    public decimal AmountAfn { get; set; }
    public DateTime Date { get; set; }
    public string? Status { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class DashboardInvoiceAggregate
{
    public int InvoiceCount { get; set; }
    public decimal TotalAmountUsd { get; set; }
    public decimal TotalAmountAfn { get; set; }
}

public class DashboardInventoryAggregate
{
    public int ActiveProducts { get; set; }
    public int ProductsInStock { get; set; }
    public int ProductsWithZeroStock { get; set; }
}

public class DashboardEmployeeAggregate
{
    public int ActiveEmployees { get; set; }
    public int InactiveEmployees { get; set; }
}
