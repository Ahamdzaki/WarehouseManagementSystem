using Microsoft.EntityFrameworkCore;
using WMS.Core.Entities;
using WMS.Core.Enums;
using WMS.Core.Interfaces.Repositories;
using WMS.Infrastructure.DatabaseContext;

namespace WMS.Infrastructure.Repositories;

public class PurchaseInvoiceRepository : IPurchaseInvoiceRepository
{
    private readonly ApplicationDbContext _context;

    public PurchaseInvoiceRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<PurchaseInvoice>> GetAllAsync(
        Guid? supplierId,
        PurchaseInvoiceStatus? status,
        DateTime? fromDate,
        DateTime? toDate)
    {
        var query = _context.PurchaseInvoices
            .Include(i => i.Supplier)
            .Include(i => i.Currency)
            .Include(i => i.Items)
                .ThenInclude(item => item.Product)
            .AsNoTracking()
            .AsQueryable();

        if (supplierId.HasValue)
            query = query.Where(i => i.SupplierId == supplierId.Value);

        if (status.HasValue)
            query = query.Where(i => i.Status == status.Value);

        if (fromDate.HasValue)
        {
            var start = fromDate.Value.Date;
            query = query.Where(i => i.InvoiceDate >= start);
        }

        if (toDate.HasValue)
        {
            var exclusiveEnd = toDate.Value.Date.AddDays(1);
            query = query.Where(i => i.InvoiceDate < exclusiveEnd);
        }

        return await query
            .OrderByDescending(i => i.InvoiceDate)
            .ThenByDescending(i => i.InvoiceNumber)
            .ToListAsync();
    }

    public async Task<PurchaseInvoice?> GetByIdAsync(Guid id)
    {
        return await _context.PurchaseInvoices
            .Include(i => i.Supplier)
            .Include(i => i.Currency)
            .Include(i => i.Items)
                .ThenInclude(item => item.Product)
            .FirstOrDefaultAsync(i => i.PurchaseInvoiceId == id);
    }

    public async Task<string> GetNextInvoiceNumberAsync()
    {
        var last = await _context.PurchaseInvoices
            .OrderByDescending(i => i.InvoiceNumber)
            .Select(i => i.InvoiceNumber)
            .FirstOrDefaultAsync();

        var next = 1;

        if (last != null &&
            int.TryParse(last.Replace("PUR-", string.Empty), out var number))
        {
            next = number + 1;
        }

        return $"PUR-{next:D6}";
    }

    public async Task AddAsync(PurchaseInvoice invoice)
    {
        await _context.PurchaseInvoices.AddAsync(invoice);
    }

    public void RemoveItems(IEnumerable<PurchaseInvoiceItem> items)
    {
        _context.PurchaseInvoiceItems.RemoveRange(items);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
