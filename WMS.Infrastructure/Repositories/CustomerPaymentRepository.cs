using Microsoft.EntityFrameworkCore;
using WMS.Core.Entities;
using WMS.Core.Interfaces.Repositories;
using WMS.Infrastructure.DatabaseContext;

namespace WMS.Infrastructure.Repositories;

public class CustomerPaymentRepository : ICustomerPaymentRepository
{
    private readonly ApplicationDbContext _context;

    public CustomerPaymentRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<CustomerPayment>> GetAllAsync(
        Guid? customerId,
        Guid? salesInvoiceId,
        DateTime? fromDate,
        DateTime? toDate)
    {
        var query = PaymentQuery();

        if (customerId.HasValue)
            query = query.Where(payment =>
                payment.SalesInvoice!.CustomerId == customerId.Value);

        if (salesInvoiceId.HasValue)
            query = query.Where(payment =>
                payment.SalesInvoiceId == salesInvoiceId.Value);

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

        return await query
            .OrderByDescending(payment => payment.PaymentDate)
            .ThenByDescending(payment => payment.CreatedAt)
            .ThenByDescending(payment => payment.CustomerPaymentId)
            .ToListAsync();
    }

    public Task<CustomerPayment?> GetByIdAsync(Guid id)
    {
        return PaymentQuery()
            .FirstOrDefaultAsync(payment => payment.CustomerPaymentId == id);
    }

    public Task<List<CustomerPayment>> GetByCustomerAsync(Guid customerId)
    {
        return PaymentQuery()
            .Where(payment => payment.SalesInvoice!.CustomerId == customerId)
            .OrderByDescending(payment => payment.PaymentDate)
            .ThenByDescending(payment => payment.CreatedAt)
            .ThenByDescending(payment => payment.CustomerPaymentId)
            .ToListAsync();
    }

    public Task<List<CustomerPayment>> GetByInvoiceAsync(Guid salesInvoiceId)
    {
        return PaymentQuery()
            .Where(payment => payment.SalesInvoiceId == salesInvoiceId)
            .OrderByDescending(payment => payment.PaymentDate)
            .ThenByDescending(payment => payment.CreatedAt)
            .ThenByDescending(payment => payment.CustomerPaymentId)
            .ToListAsync();
    }

    public Task AddAsync(CustomerPayment payment)
    {
        return _context.CustomerPayments.AddAsync(payment).AsTask();
    }

    public Task SaveChangesAsync()
    {
        return _context.SaveChangesAsync();
    }

    private IQueryable<CustomerPayment> PaymentQuery()
    {
        return _context.CustomerPayments
            .Include(payment => payment.SalesInvoice)
                .ThenInclude(invoice => invoice!.Customer)
            .Include(payment => payment.SalesInvoice)
                .ThenInclude(invoice => invoice!.Currency)
            .Include(payment => payment.Currency)
            .AsNoTracking();
    }
}
