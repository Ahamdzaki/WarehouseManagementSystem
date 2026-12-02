using WMS.Core.DTOs;
using WMS.Core.Enums;
using WMS.Core.Interfaces.Repositories;
using WMS.Core.Interfaces.Services;

using WMS.Infrastructure.Excel;

namespace WMS.Infrastructure.Services;

public class SupplierDebtService : ISupplierDebtService
{
    private readonly ISupplierDebtRepository _debtRepository;

    public SupplierDebtService(ISupplierDebtRepository debtRepository)
    {
        _debtRepository = debtRepository;
    }

    public Task<List<SupplierDebtSummaryResponse>> GetAllAsync()
    {
        return _debtRepository.GetAllSummariesAsync();
    }

    public async Task<byte[]> ExportAsync()
    {
        var summaries = await GetAllAsync();
        return ExcelReports.SupplierDebts(summaries);
    }

    public async Task<SupplierDebtSummaryResponse?> GetBySupplierAsync(Guid supplierId)
    {
        return await _debtRepository.GetSummaryAsync(supplierId);
    }

    public async Task<List<SupplierDebtInvoiceResponse>?> GetInvoicesAsync(
        Guid supplierId,
        DateTime? fromDate,
        DateTime? toDate,
        PaymentStatus? paymentStatus)
    {
        if (fromDate.HasValue && toDate.HasValue &&
            fromDate.Value.Date > toDate.Value.Date)
        {
            throw new ArgumentException(
                "The start date cannot be later than the end date.");
        }

        if (!await _debtRepository.SupplierExistsAsync(supplierId))
            return null;

        var invoices = await _debtRepository.GetSupplierInvoicesAsync(
            supplierId,
            fromDate,
            toDate,
            paymentStatus);

        return invoices.Select(invoice => new SupplierDebtInvoiceResponse
        {
            PurchaseInvoiceId = invoice.PurchaseInvoiceId,
            InvoiceNumber = invoice.InvoiceNumber,
            SupplierId = invoice.SupplierId,
            InvoiceDate = invoice.InvoiceDate,
            CurrencyId = invoice.CurrencyId,
            CurrencyCode = invoice.Currency?.CurrencyCode,
            TotalAmount = invoice.TotalAmount,
            PaidAmount = invoice.PaidAmount,
            RemainingAmount = invoice.RemainingAmount,
            TotalAmountUsd = invoice.TotalAmountUsd,
            TotalAmountAfn = invoice.TotalAmountAfn,
            PaidAmountUsd = invoice.PaidAmountUsd,
            PaidAmountAfn = invoice.PaidAmountAfn,
            RemainingAmountUsd = Math.Max(
                invoice.TotalAmountUsd - invoice.PaidAmountUsd,
                0m),
            RemainingAmountAfn = Math.Max(
                invoice.TotalAmountAfn - invoice.PaidAmountAfn,
                0m),
            PaymentStatus = invoice.PaymentStatus.ToString(),
            InvoiceStatus = invoice.Status.ToString()
        }).ToList();
    }
}
