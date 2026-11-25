using Microsoft.EntityFrameworkCore;
using WMS.Core.DTOs;
using WMS.Core.Entities;
using WMS.Core.Enums;
using WMS.Core.Interfaces.Repositories;
using WMS.Infrastructure.DatabaseContext;

namespace WMS.Infrastructure.Repositories;

public class CustomerDebtRepository : ICustomerDebtRepository
{
    private readonly ApplicationDbContext _context;

    public CustomerDebtRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<List<CustomerDebtSummaryResponse>> GetAllSummariesAsync()
    {
        return SummaryQuery()
            .OrderBy(summary => summary.CustomerName)
            .ToListAsync();
    }

    public Task<CustomerDebtSummaryResponse?> GetSummaryAsync(Guid customerId)
    {
        return SummaryQuery()
            .FirstOrDefaultAsync(summary => summary.CustomerId == customerId);
    }

    public Task<bool> CustomerExistsAsync(Guid customerId)
    {
        return _context.Customers
            .AnyAsync(customer => customer.CustomerId == customerId);
    }

    public async Task<List<SalesInvoice>> GetCustomerInvoicesAsync(
        Guid customerId,
        DateTime? fromDate,
        DateTime? toDate,
        PaymentStatus? paymentStatus)
    {
        var query = _context.SalesInvoices
            .Include(invoice => invoice.Currency)
            .AsNoTracking()
            .Where(invoice => invoice.CustomerId == customerId &&
                              invoice.Status == InvoiceStatus.Confirmed);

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
        {
            query = paymentStatus.Value switch
            {
                PaymentStatus.Unpaid => query.Where(invoice => invoice.PaidAmount <= 0),
                PaymentStatus.PartiallyPaid => query.Where(invoice =>
                    invoice.PaidAmount > 0 && invoice.PaidAmount < invoice.TotalAmount),
                PaymentStatus.Paid => query.Where(invoice =>
                    invoice.PaidAmount >= invoice.TotalAmount),
                _ => query
            };
        }

        return await query
            .OrderByDescending(invoice => invoice.InvoiceDate)
            .ThenByDescending(invoice => invoice.InvoiceNumber)
            .ToListAsync();
    }

    private IQueryable<CustomerDebtSummaryResponse> SummaryQuery()
    {
        var confirmedInvoices = _context.SalesInvoices
            .Where(invoice => invoice.Status == InvoiceStatus.Confirmed);

        return _context.Customers
            .AsNoTracking()
            .Select(customer => new CustomerDebtSummaryResponse
            {
                CustomerId = customer.CustomerId,
                CustomerName = customer.CustomerName,
                ConfirmedInvoiceCount = confirmedInvoices.Count(invoice =>
                    invoice.CustomerId == customer.CustomerId),
                TotalInvoiceAmountUsd = confirmedInvoices
                    .Where(invoice => invoice.CustomerId == customer.CustomerId)
                    .Select(invoice => (decimal?)invoice.TotalAmountUsd)
                    .Sum() ?? 0m,
                TotalInvoiceAmountAfn = confirmedInvoices
                    .Where(invoice => invoice.CustomerId == customer.CustomerId)
                    .Select(invoice => (decimal?)invoice.TotalAmountAfn)
                    .Sum() ?? 0m,
                TotalPaidAmountUsd = confirmedInvoices
                    .Where(invoice => invoice.CustomerId == customer.CustomerId)
                    .Select(invoice => (decimal?)invoice.PaidAmountUsd)
                    .Sum() ?? 0m,
                TotalPaidAmountAfn = confirmedInvoices
                    .Where(invoice => invoice.CustomerId == customer.CustomerId)
                    .Select(invoice => (decimal?)invoice.PaidAmountAfn)
                    .Sum() ?? 0m,
                TotalRemainingDebtUsd = confirmedInvoices
                    .Where(invoice => invoice.CustomerId == customer.CustomerId)
                    .Select(invoice => (decimal?)(
                        invoice.TotalAmountUsd - invoice.PaidAmountUsd))
                    .Sum() ?? 0m,
                TotalRemainingDebtAfn = confirmedInvoices
                    .Where(invoice => invoice.CustomerId == customer.CustomerId)
                    .Select(invoice => (decimal?)(
                        invoice.TotalAmountAfn - invoice.PaidAmountAfn))
                    .Sum() ?? 0m,
                UnpaidInvoiceCount = confirmedInvoices.Count(invoice =>
                    invoice.CustomerId == customer.CustomerId &&
                    invoice.PaidAmount <= 0),
                PartiallyPaidInvoiceCount = confirmedInvoices.Count(invoice =>
                    invoice.CustomerId == customer.CustomerId &&
                    invoice.PaidAmount > 0 &&
                    invoice.PaidAmount < invoice.TotalAmount),
                FullyPaidInvoiceCount = confirmedInvoices.Count(invoice =>
                    invoice.CustomerId == customer.CustomerId &&
                    invoice.PaidAmount >= invoice.TotalAmount)
            });
    }
}
