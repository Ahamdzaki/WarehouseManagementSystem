using WMS.Core.DTOs;

namespace WMS.Core.Interfaces.Services;

public interface ISupplierPaymentService
{
    Task<SupplierPaymentResponse> CreateAsync(CreateSupplierPaymentRequest request);

    Task<List<SupplierPaymentResponse>> GetAllAsync(
        Guid? supplierId,
        Guid? purchaseInvoiceId,
        DateTime? fromDate,
        DateTime? toDate);

    Task<byte[]> ExportAsync(
        Guid? supplierId,
        Guid? purchaseInvoiceId,
        DateTime? fromDate,
        DateTime? toDate);

    Task<SupplierPaymentResponse?> GetByIdAsync(Guid id);

    Task<List<SupplierPaymentResponse>?> GetBySupplierAsync(Guid supplierId);

    Task<List<SupplierPaymentResponse>?> GetByInvoiceAsync(Guid purchaseInvoiceId);
}
