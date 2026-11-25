using WMS.Core.DTOs;
using WMS.Core.Enums;

namespace WMS.Core.Interfaces.Services;

public interface IPurchaseInvoiceService
{
    Task<List<PurchaseInvoiceResponse>> GetAllAsync(
        Guid? supplierId,
        PurchaseInvoiceStatus? status,
        DateTime? fromDate,
        DateTime? toDate);

    Task<PurchaseInvoiceResponse?> GetByIdAsync(Guid id);
    Task<(string InvoiceNumber, byte[] Content)?> DownloadPdfAsync(Guid id);

    Task<List<PurchaseInvoiceItemResponse>?> GetItemsAsync(Guid id);

    Task<PurchaseInvoiceResponse> CreateAsync(
        CreatePurchaseInvoiceRequest request);

    Task<PurchaseInvoiceResponse?> UpdateAsync(
        Guid id,
        UpdatePurchaseInvoiceRequest request);

    Task<PurchaseInvoiceResponse?> ConfirmAsync(Guid id);

    Task<PurchaseInvoiceResponse?> CancelAsync(Guid id);
}
