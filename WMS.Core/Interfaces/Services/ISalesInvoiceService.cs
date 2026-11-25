using WMS.Core.DTOs;

namespace WMS.Core.Interfaces.Services;

public interface ISalesInvoiceService
{
    Task<List<SalesInvoiceResponse>> GetAllAsync();
    Task<SalesInvoiceResponse?> GetByIdAsync(Guid id);
    Task<(string InvoiceNumber, byte[] Content)?> DownloadPdfAsync(Guid id);
    Task<SalesInvoiceResponse> CreateAsync(CreateSalesInvoiceRequest request);
    Task<SalesInvoiceResponse?> UpdateAsync(Guid id, UpdateSalesInvoiceRequest request);
    Task<SalesInvoiceResponse?> ConfirmAsync(Guid id);
    Task<SalesInvoiceResponse?> CancelAsync(Guid id);
    Task<SalesInvoiceResponse?> AddPaymentAsync(Guid id, AddPaymentRequest request);
}