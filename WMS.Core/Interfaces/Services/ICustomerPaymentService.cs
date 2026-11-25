using WMS.Core.DTOs;

namespace WMS.Core.Interfaces.Services;

public interface ICustomerPaymentService
{
    Task<CustomerPaymentResponse?> CreateAsync(CreateCustomerPaymentRequest request);
    Task<CustomerPaymentResponse?> AddLegacyPaymentAsync(Guid salesInvoiceId, AddPaymentRequest request);

    Task<List<CustomerPaymentResponse>> GetAllAsync(
        Guid? customerId,
        Guid? salesInvoiceId,
        DateTime? fromDate,
        DateTime? toDate);

    Task<byte[]> ExportAsync(
        Guid? customerId,
        Guid? salesInvoiceId,
        DateTime? fromDate,
        DateTime? toDate);

    Task<CustomerPaymentResponse?> GetByIdAsync(Guid id);
    Task<List<CustomerPaymentResponse>?> GetByCustomerAsync(Guid customerId);
    Task<List<CustomerPaymentResponse>?> GetByInvoiceAsync(Guid salesInvoiceId);
}
