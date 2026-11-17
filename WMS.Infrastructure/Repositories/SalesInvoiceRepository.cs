using Microsoft.EntityFrameworkCore;
using WMS.Core.Entities;
using WMS.Core.Interfaces.Repositories;
using WMS.Infrastructure.DatabaseContext;

namespace WMS.Infrastructure.Repositories;

public class SalesInvoiceRepository : ISalesInvoiceRepository
{
    private readonly ApplicationDbContext _context;

    public SalesInvoiceRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    // Read-only list, newest first.
    public async Task<List<SalesInvoice>> GetAllAsync()
    {
        return await _context.SalesInvoices
            .Include(s => s.Customer)
            .Include(s => s.Currency)
            .Include(s => s.Items)
                .ThenInclude(i => i.Product)
            .AsNoTracking()
            .OrderByDescending(s => s.InvoiceDate)
            .ThenByDescending(s => s.InvoiceNumber)
            .ToListAsync();
    }

    // Tracked, because the service changes the invoice and the product stock.
    public async Task<SalesInvoice?> GetByIdAsync(Guid id)
    {
        return await _context.SalesInvoices
            .Include(s => s.Customer)
            .Include(s => s.Currency)
            .Include(s => s.Items)
                .ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(s => s.SalesInvoiceId == id);
    }

    // INV-000001, INV-000002, ... The unique index is the safety net.
    public async Task<string> GetNextInvoiceNumberAsync()
    {
        var last = await _context.SalesInvoices
            .OrderByDescending(s => s.InvoiceNumber)
            .Select(s => s.InvoiceNumber)
            .FirstOrDefaultAsync();

        var next = 1;

        if (last != null && int.TryParse(last.Replace("INV-", ""), out var number))
            next = number + 1;

        return $"INV-{next:D6}";
    }

    public async Task AddAsync(SalesInvoice invoice)
    {
        await _context.SalesInvoices.AddAsync(invoice);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}