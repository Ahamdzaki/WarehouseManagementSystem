using WMS.Core.DTOs;
using WMS.Core.Entities;

namespace WMS.Core.Interfaces.Repositories;

public interface ICustomerPaymentRepository
{
    Task<List<CustomerPayment>> GetAllAsync(
        Guid? customerId,
        Guid? salesInvoiceId,
        DateTime? fromDate,
        DateTime? toDate);

    Task<List<CustomerPaymentExportRow>> GetForExportAsync(
        Guid? customerId,
        Guid? salesInvoiceId,
        DateTime? fromDate,
        DateTime? toDate);

    Task<CustomerPayment?> GetByIdAsync(Guid id);
    Task<List<CustomerPayment>> GetByCustomerAsync(Guid customerId);
    Task<List<CustomerPayment>> GetByInvoiceAsync(Guid salesInvoiceId);
    Task AddAsync(CustomerPayment payment);
    Task SaveChangesAsync();
}
