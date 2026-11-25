using WMS.Core.DTOs;
using WMS.Core.Enums;

namespace WMS.Core.Interfaces.Services;

public interface ISupplierDebtService
{
    Task<List<SupplierDebtSummaryResponse>> GetAllAsync();
    Task<byte[]> ExportAsync();

    Task<SupplierDebtSummaryResponse?> GetBySupplierAsync(Guid supplierId);

    Task<List<SupplierDebtInvoiceResponse>?> GetInvoicesAsync(
        Guid supplierId,
        DateTime? fromDate,
        DateTime? toDate,
        PaymentStatus? paymentStatus);
}
