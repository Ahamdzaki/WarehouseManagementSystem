using WMS.Core.DTOs;
using WMS.Core.Entities;
using WMS.Core.Enums;

namespace WMS.Core.Interfaces.Repositories;

public interface ISupplierDebtRepository
{
    Task<List<SupplierDebtSummaryResponse>> GetAllSummariesAsync();

    Task<SupplierDebtSummaryResponse?> GetSummaryAsync(Guid supplierId);

    Task<bool> SupplierExistsAsync(Guid supplierId);

    Task<List<PurchaseInvoice>> GetSupplierInvoicesAsync(
        Guid supplierId,
        DateTime? fromDate,
        DateTime? toDate,
        PaymentStatus? paymentStatus);
}
