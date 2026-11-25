using WMS.Core.DTOs;
using WMS.Core.Entities;

namespace WMS.Core.Interfaces.Repositories;

public interface ISupplierPaymentRepository
{
    Task<List<SupplierPayment>> GetAllAsync(
        Guid? supplierId,
        Guid? purchaseInvoiceId,
        DateTime? fromDate,
        DateTime? toDate);

    Task<List<SupplierPaymentExportRow>> GetForExportAsync(
        Guid? supplierId,
        Guid? purchaseInvoiceId,
        DateTime? fromDate,
        DateTime? toDate);

    Task<SupplierPayment?> GetByIdAsync(Guid id);

    Task<List<SupplierPayment>> GetBySupplierAsync(Guid supplierId);

    Task<List<SupplierPayment>> GetByInvoiceAsync(Guid purchaseInvoiceId);

    Task AddAsync(SupplierPayment payment);

    Task SaveChangesAsync();
}
