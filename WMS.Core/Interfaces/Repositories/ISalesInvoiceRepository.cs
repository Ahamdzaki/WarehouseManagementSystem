using WMS.Core.Entities;

namespace WMS.Core.Interfaces.Repositories;

public interface ISalesInvoiceRepository
{
    Task<List<SalesInvoice>> GetAllAsync();

    Task<SalesInvoice?> GetByIdAsync(Guid id);

    Task<string> GetNextInvoiceNumberAsync();

    Task AddAsync(SalesInvoice invoice);

    Task SaveChangesAsync();
}