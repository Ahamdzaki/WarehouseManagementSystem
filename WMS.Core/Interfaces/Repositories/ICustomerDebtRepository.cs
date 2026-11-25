using WMS.Core.DTOs;
using WMS.Core.Entities;
using WMS.Core.Enums;

namespace WMS.Core.Interfaces.Repositories;

public interface ICustomerDebtRepository
{
    Task<List<CustomerDebtSummaryResponse>> GetAllSummariesAsync();
    Task<CustomerDebtSummaryResponse?> GetSummaryAsync(Guid customerId);
    Task<bool> CustomerExistsAsync(Guid customerId);
    Task<List<SalesInvoice>> GetCustomerInvoicesAsync(
        Guid customerId,
        DateTime? fromDate,
        DateTime? toDate,
        PaymentStatus? paymentStatus);
}
