using WMS.Core.Entities;
using WMS.Core.Enums;

namespace WMS.Core.Interfaces.Repositories;

public interface IPurchaseInvoiceRepository
{
    Task<List<PurchaseInvoice>> GetAllAsync(
        Guid? supplierId,
        PurchaseInvoiceStatus? status,
        DateTime? fromDate,
        DateTime? toDate);

    Task<PurchaseInvoice?> GetByIdAsync(Guid id);

    Task<string> GetNextInvoiceNumberAsync();

    Task AddAsync(PurchaseInvoice invoice);

    // Lines are not deleted with their invoice, so replaced lines are removed here.
    void RemoveItems(IEnumerable<PurchaseInvoiceItem> items);

    Task SaveChangesAsync();
}
