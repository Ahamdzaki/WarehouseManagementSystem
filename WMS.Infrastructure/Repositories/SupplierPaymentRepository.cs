using Microsoft.EntityFrameworkCore;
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
        var query = PaymentQuery();

        if (supplierId.HasValue)
            query = query.Where(p => p.SupplierId == supplierId.Value);

        if (purchaseInvoiceId.HasValue)
            query = query.Where(p => p.PurchaseInvoiceId == purchaseInvoiceId.Value);

        if (fromDate.HasValue)
        {
            var start = fromDate.Value.Date;
            query = query.Where(p => p.PaymentDate >= start);
        }

        if (toDate.HasValue)
        {
            var exclusiveEnd = toDate.Value.Date.AddDays(1);
            query = query.Where(p => p.PaymentDate < exclusiveEnd);
        }

        return await query
            .OrderByDescending(p => p.PaymentDate)
            .ThenByDescending(p => p.CreatedAt)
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

    private IQueryable<SupplierPayment> PaymentQuery()
    {
        return _context.SupplierPayments
            .Include(p => p.PurchaseInvoice)
                .ThenInclude(invoice => invoice!.Currency)
            .Include(p => p.Supplier)
            .Include(p => p.Currency)
            .AsNoTracking();
    }
}
