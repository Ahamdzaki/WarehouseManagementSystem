using WMS.Core.DTOs;
using WMS.Core.Interfaces.Repositories;
using WMS.Core.Interfaces.Services;

namespace WMS.Infrastructure.Services;

public class DashboardService : IDashboardService
{
    private readonly IDashboardRepository _dashboardRepository;
    private readonly ICustomerDebtRepository _customerDebtRepository;
    private readonly ISupplierDebtRepository _supplierDebtRepository;

    public DashboardService(
        IDashboardRepository dashboardRepository,
        ICustomerDebtRepository customerDebtRepository,
        ISupplierDebtRepository supplierDebtRepository)
    {
        _dashboardRepository = dashboardRepository;
        _customerDebtRepository = customerDebtRepository;
        _supplierDebtRepository = supplierDebtRepository;
    }

    public async Task<DashboardResponse> GetDashboardAsync()
    {
        // Kabul is UTC+04:30. InvoiceDate is a business-date value, not an
        // instant, so compare it with the Kabul calendar date.
        var utcNow = DateTime.UtcNow;
        var kabulNow = utcNow.AddHours(4).AddMinutes(30);
        var today = DateTime.SpecifyKind(kabulNow.Date, DateTimeKind.Unspecified);
        var tomorrow = today.AddDays(1);

        var sales = await _dashboardRepository.GetTodaySalesAsync(today, tomorrow);
        var purchases = await _dashboardRepository.GetTodayPurchasesAsync(today, tomorrow);
        var inventory = await _dashboardRepository.GetInventorySummaryAsync();
        var employees = await _dashboardRepository.GetEmployeeSummaryAsync();
        var customerDebts = await _customerDebtRepository.GetAllSummariesAsync();
        var supplierDebts = await _supplierDebtRepository.GetAllSummariesAsync();
        var activities = await _dashboardRepository.GetRecentActivitiesAsync(10);

        var customerWithDebt = customerDebts
            .Where(summary =>
                summary.TotalRemainingDebtUsd > 0m ||
                summary.TotalRemainingDebtAfn > 0m)
            .ToList();

        var supplierWithDebt = supplierDebts
            .Where(summary =>
                summary.TotalRemainingDebtUsd > 0m ||
                summary.TotalRemainingDebtAfn > 0m)
            .ToList();

        return new DashboardResponse
        {
            BusinessDate = today,
            TimeZone = "Asia/Kabul (UTC+04:30)",
            Sales = new DashboardInvoiceSummary
            {
                InvoiceCount = sales.InvoiceCount,
                TotalAmountUsd = sales.TotalAmountUsd,
                TotalAmountAfn = sales.TotalAmountAfn
            },
            Purchases = new DashboardInvoiceSummary
            {
                InvoiceCount = purchases.InvoiceCount,
                TotalAmountUsd = purchases.TotalAmountUsd,
                TotalAmountAfn = purchases.TotalAmountAfn
            },
            CustomerDebts = new DashboardDebtSummary
            {
                OutstandingUsd = customerWithDebt.Sum(summary =>
                    summary.TotalRemainingDebtUsd),
                OutstandingAfn = customerWithDebt.Sum(summary =>
                    summary.TotalRemainingDebtAfn),
                EntitiesWithOutstandingDebt = customerWithDebt.Count
            },
            SupplierDebts = new DashboardDebtSummary
            {
                OutstandingUsd = supplierWithDebt.Sum(summary =>
                    summary.TotalRemainingDebtUsd),
                OutstandingAfn = supplierWithDebt.Sum(summary =>
                    summary.TotalRemainingDebtAfn),
                EntitiesWithOutstandingDebt = supplierWithDebt.Count
            },
            Inventory = new DashboardInventorySummary
            {
                ActiveProducts = inventory.ActiveProducts,
                ProductsInStock = inventory.ProductsInStock,
                ProductsWithZeroStock = inventory.ProductsWithZeroStock
            },
            Employees = new DashboardEmployeeSummary
            {
                ActiveEmployees = employees.ActiveEmployees,
                InactiveEmployees = employees.InactiveEmployees
            },
            RecentActivities = activities
        };
    }
}
