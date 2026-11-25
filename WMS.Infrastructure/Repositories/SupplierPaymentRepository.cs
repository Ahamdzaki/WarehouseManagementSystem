using Microsoft.EntityFrameworkCore;
using WMS.Core.DTOs;
using WMS.Core.Entities;
using WMS.Core.Interfaces.Repositories;
using WMS.Infrastructure.DatabaseContext;

namespace WMS.Infrastructure.Repositories;

public class SupplierPaymentRepository : ISupplierPaymentRepository
{
    private readonly ApplicationDbContext _context;

    public SupplierPaymentRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<SupplierPayment>> GetAllAsync(
        Guid? supplierId,
        Guid? purchaseInvoiceId,
        DateTime? fromDate,
        DateTime? toDate)
    {
        return await ApplyFilters(
                PaymentQuery(), supplierId, purchaseInvoiceId, fromDate, toDate)
            .OrderByDescending(payment => payment.PaymentDate)
            .ThenByDescending(payment => payment.CreatedAt)
            .ToListAsync();
    }

    public Task<List<SupplierPaymentExportRow>> GetForExportAsync(
        Guid? supplierId,
        Guid? purchaseInvoiceId,
        DateTime? fromDate,
        DateTime? toDate)
    {
        return ApplyFilters(
                _context.SupplierPayments.AsNoTracking(),
                supplierId, purchaseInvoiceId, fromDate, toDate)
            .OrderByDescending(payment => payment.PaymentDate)
            .ThenByDescending(payment => payment.CreatedAt)
            .Select(payment => new SupplierPaymentExportRow
            {
                ReferenceNumber = payment.ReferenceNumber,
                InvoiceNumber = payment.PurchaseInvoice!.InvoiceNumber,
                SupplierName = payment.Supplier!.SupplierName,
                CurrencyCode = payment.Currency!.CurrencyCode,
                Amount = payment.Amount,
                InvoiceCurrencyCode = payment.PurchaseInvoice!.Currency!.CurrencyCode,
                AmountInInvoiceCurrency = payment.AmountInInvoiceCurrency,
                AmountUsd = payment.AmountUsd,
                AmountAfn = payment.AmountAfn,
                ExchangeRate = payment.ExchangeRate,
                ExchangeRateDate = payment.ExchangeRateDate,
                PaymentDate = payment.PaymentDate,
                PaymentMethod = payment.PaymentMethod,
                Notes = payment.Notes
            })
            .ToListAsync();
    }

    public async Task<SupplierPayment?> GetByIdAsync(Guid id)
    {
        return await PaymentQuery()
            .FirstOrDefaultAsync(p => p.SupplierPaymentId == id);
    }

    public async Task<List<SupplierPayment>> GetBySupplierAsync(Guid supplierId)
    {
        return await PaymentQuery()
            .Where(p => p.SupplierId == supplierId)
            .OrderByDescending(p => p.PaymentDate)
            .ThenByDescending(p => p.CreatedAt)
            .ToListAsync();
    }

    public async Task<List<SupplierPayment>> GetByInvoiceAsync(Guid purchaseInvoiceId)
    {
        return await PaymentQuery()
            .Where(p => p.PurchaseInvoiceId == purchaseInvoiceId)
            .OrderByDescending(p => p.PaymentDate)
            .ThenByDescending(p => p.CreatedAt)
            .ToListAsync();
    }

    public async Task AddAsync(SupplierPayment payment)
    {
        await _context.SupplierPayments.AddAsync(payment);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }

    private static IQueryable<SupplierPayment> ApplyFilters(
        IQueryable<SupplierPayment> query,
        Guid? supplierId,
        Guid? purchaseInvoiceId,
        DateTime? fromDate,
        DateTime? toDate)
    {
        if (supplierId.HasValue)
            query = query.Where(payment => payment.SupplierId == supplierId.Value);

        if (purchaseInvoiceId.HasValue)
            query = query.Where(payment =>
                payment.PurchaseInvoiceId == purchaseInvoiceId.Value);

        if (fromDate.HasValue)
        {
            var start = fromDate.Value.Date;
            query = query.Where(payment => payment.PaymentDate >= start);
        }

        if (toDate.HasValue)
        {
            var exclusiveEnd = toDate.Value.Date.AddDays(1);
            query = query.Where(payment => payment.PaymentDate < exclusiveEnd);
        }

        return query;
    }

    private IQueryable<SupplierPayment> PaymentQuery()
    {
        return _context.SupplierPayments
            .Include(payment => payment.PurchaseInvoice)
                .ThenInclude(invoice => invoice!.Currency)
            .Include(payment => payment.Supplier)
            .Include(payment => payment.Currency)
            .AsNoTracking();
    }
}
