using Microsoft.EntityFrameworkCore;
using WMS.Core.DTOs;
using WMS.Core.Entities;
using WMS.Core.Enums;
using WMS.Core.Interfaces.Repositories;
using WMS.Infrastructure.DatabaseContext;

namespace WMS.Infrastructure.Repositories;

public class SupplierDebtRepository : ISupplierDebtRepository
{
    private readonly ApplicationDbContext _context;

    public SupplierDebtRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<SupplierDebtSummaryResponse>> GetAllSummariesAsync()
    {
        return await SummaryQuery()
            .OrderBy(summary => summary.SupplierName)
            .ToListAsync();
    }

    public async Task<SupplierDebtSummaryResponse?> GetSummaryAsync(Guid supplierId)
    {
        return await SummaryQuery()
            .FirstOrDefaultAsync(summary => summary.SupplierId == supplierId);
    }

    public async Task<bool> SupplierExistsAsync(Guid supplierId)
    {
        return await _context.Suppliers
            .AnyAsync(supplier => supplier.SupplierId == supplierId);
    }

    public async Task<List<PurchaseInvoice>> GetSupplierInvoicesAsync(
        Guid supplierId,
        DateTime? fromDate,
        DateTime? toDate,
        PaymentStatus? paymentStatus)
    {
        var query = _context.PurchaseInvoices
            .Include(invoice => invoice.Currency)
            .AsNoTracking()
            .Where(invoice =>
                invoice.SupplierId == supplierId &&
                invoice.Status == PurchaseInvoiceStatus.Confirmed);

        if (fromDate.HasValue)
        {
            var start = fromDate.Value.Date;
            query = query.Where(invoice => invoice.InvoiceDate >= start);
        }

        if (toDate.HasValue)
        {
            var exclusiveEnd = toDate.Value.Date.AddDays(1);
            query = query.Where(invoice => invoice.InvoiceDate < exclusiveEnd);
        }

        if (paymentStatus.HasValue)
            query = query.Where(invoice => invoice.PaymentStatus == paymentStatus.Value);

        return await query
            .OrderByDescending(invoice => invoice.InvoiceDate)
            .ThenByDescending(invoice => invoice.InvoiceNumber)
            .ToListAsync();
    }

    private IQueryable<SupplierDebtSummaryResponse> SummaryQuery()
    {
        var confirmedInvoices = _context.PurchaseInvoices
            .Where(invoice => invoice.Status == PurchaseInvoiceStatus.Confirmed);

        return _context.Suppliers
            .AsNoTracking()
            .Select(supplier => new SupplierDebtSummaryResponse
            {
                SupplierId = supplier.SupplierId,
                SupplierName = supplier.SupplierName,
                ConfirmedInvoiceCount = confirmedInvoices
                    .Count(invoice => invoice.SupplierId == supplier.SupplierId),
                TotalInvoiceAmountUsd = confirmedInvoices
                    .Where(invoice => invoice.SupplierId == supplier.SupplierId)
                    .Select(invoice => (decimal?)invoice.TotalAmountUsd)
                    .Sum() ?? 0m,
                TotalInvoiceAmountAfn = confirmedInvoices
                    .Where(invoice => invoice.SupplierId == supplier.SupplierId)
                    .Select(invoice => (decimal?)invoice.TotalAmountAfn)
                    .Sum() ?? 0m,
                TotalPaidAmountUsd = confirmedInvoices
                    .Where(invoice => invoice.SupplierId == supplier.SupplierId)
                    .Select(invoice => (decimal?)invoice.PaidAmountUsd)
                    .Sum() ?? 0m,
                TotalPaidAmountAfn = confirmedInvoices
                    .Where(invoice => invoice.SupplierId == supplier.SupplierId)
                    .Select(invoice => (decimal?)invoice.PaidAmountAfn)
                    .Sum() ?? 0m,
                TotalRemainingDebtUsd = confirmedInvoices
                    .Where(invoice => invoice.SupplierId == supplier.SupplierId)
                    .Select(invoice => (decimal?)(
                        invoice.TotalAmountUsd - invoice.PaidAmountUsd))
                    .Sum() ?? 0m,
                TotalRemainingDebtAfn = confirmedInvoices
                    .Where(invoice => invoice.SupplierId == supplier.SupplierId)
                    .Select(invoice => (decimal?)(
                        invoice.TotalAmountAfn - invoice.PaidAmountAfn))
                    .Sum() ?? 0m,
                UnpaidInvoiceCount = confirmedInvoices.Count(invoice =>
                    invoice.SupplierId == supplier.SupplierId &&
                    invoice.PaymentStatus == PaymentStatus.Unpaid),
                PartiallyPaidInvoiceCount = confirmedInvoices.Count(invoice =>
                    invoice.SupplierId == supplier.SupplierId &&
                    invoice.PaymentStatus == PaymentStatus.PartiallyPaid),
                FullyPaidInvoiceCount = confirmedInvoices.Count(invoice =>
                    invoice.SupplierId == supplier.SupplierId &&
                    invoice.PaymentStatus == PaymentStatus.Paid)
            });
    }
}
