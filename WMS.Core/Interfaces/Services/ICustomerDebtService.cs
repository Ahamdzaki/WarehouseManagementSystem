using WMS.Core.DTOs;
using WMS.Core.Enums;

namespace WMS.Core.Interfaces.Services;

public interface ICustomerDebtService
{
    Task<List<CustomerDebtSummaryResponse>> GetAllAsync();
    Task<byte[]> ExportAsync();
    Task<CustomerDebtSummaryResponse?> GetByCustomerAsync(Guid customerId);
    Task<List<CustomerDebtInvoiceResponse>?> GetInvoicesAsync(
        Guid customerId,
        DateTime? fromDate,
        DateTime? toDate,
        PaymentStatus? paymentStatus);
}
