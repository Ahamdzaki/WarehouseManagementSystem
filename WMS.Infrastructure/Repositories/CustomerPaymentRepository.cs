using Microsoft.EntityFrameworkCore;
using WMS.Core.DTOs;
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
        return await ApplyFilters(
                PaymentQuery(), customerId, salesInvoiceId, fromDate, toDate)
            .OrderByDescending(payment => payment.PaymentDate)
            .ThenByDescending(payment => payment.CreatedAt)
            .ThenByDescending(payment => payment.CustomerPaymentId)
            .ToListAsync();
    }

    public Task<List<CustomerPaymentExportRow>> GetForExportAsync(
        Guid? customerId,
        Guid? salesInvoiceId,
        DateTime? fromDate,
        DateTime? toDate)
    {
        return ApplyFilters(
                _context.CustomerPayments.AsNoTracking(),
                customerId, salesInvoiceId, fromDate, toDate)
            .OrderByDescending(payment => payment.PaymentDate)
            .ThenByDescending(payment => payment.CreatedAt)
            .ThenByDescending(payment => payment.CustomerPaymentId)
            .Select(payment => new CustomerPaymentExportRow
            {
                ReferenceNumber = payment.ReferenceNumber,
                InvoiceNumber = payment.SalesInvoice!.InvoiceNumber,
                CustomerName = payment.SalesInvoice!.Customer!.CustomerName,
                CurrencyCode = payment.Currency!.CurrencyCode,
                Amount = payment.Amount,
                InvoiceCurrencyCode = payment.SalesInvoice!.Currency!.CurrencyCode,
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

    private static IQueryable<CustomerPayment> ApplyFilters(
        IQueryable<CustomerPayment> query,
        Guid? customerId,
        Guid? salesInvoiceId,
        DateTime? fromDate,
        DateTime? toDate)
    {
        if (customerId.HasValue)
            query = query.Where(payment =>
                payment.SalesInvoice!.CustomerId == customerId.Value);

        if (salesInvoiceId.HasValue)
            query = query.Where(payment => payment.SalesInvoiceId == salesInvoiceId.Value);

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
