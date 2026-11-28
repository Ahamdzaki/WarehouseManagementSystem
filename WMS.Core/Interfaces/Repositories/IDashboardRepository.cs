using WMS.Core.DTOs;

namespace WMS.Core.Interfaces.Repositories;

public interface IDashboardRepository
{
    Task<DashboardInvoiceAggregate> GetTodaySalesAsync(
        DateTime fromDate,
        DateTime toDate);

    Task<DashboardInvoiceAggregate> GetTodayPurchasesAsync(
        DateTime fromDate,
        DateTime toDate);

    Task<DashboardInventoryAggregate> GetInventorySummaryAsync();
    Task<DashboardEmployeeAggregate> GetEmployeeSummaryAsync();
    Task<List<DashboardActivityResponse>> GetRecentActivitiesAsync(int perTypeLimit);
}
