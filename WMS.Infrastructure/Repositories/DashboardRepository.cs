using Microsoft.EntityFrameworkCore;
using WMS.Core.DTOs;
using WMS.Core.Enums;
using WMS.Core.Interfaces.Repositories;
using WMS.Infrastructure.DatabaseContext;

namespace WMS.Infrastructure.Repositories;

public class DashboardRepository : IDashboardRepository
{
    private readonly ApplicationDbContext _context;

    public DashboardRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<DashboardInvoiceAggregate> GetTodaySalesAsync(
        DateTime fromDate,
        DateTime toDate)
    {
        var sales = await _context.SalesInvoices
            .AsNoTracking()
            .Where(invoice =>
                invoice.Status == InvoiceStatus.Confirmed &&
                invoice.InvoiceDate >= fromDate &&
                invoice.InvoiceDate < toDate)
            .GroupBy(invoice => 1)
            .Select(group => new DashboardInvoiceAggregate
            {
                InvoiceCount = group.Count(),
                TotalAmountUsd = group.Sum(invoice => invoice.TotalAmountUsd),
                TotalAmountAfn = group.Sum(invoice => invoice.TotalAmountAfn)
            })
            .FirstOrDefaultAsync();

        return sales ?? new DashboardInvoiceAggregate();
    }

    public async Task<DashboardInvoiceAggregate> GetTodayPurchasesAsync(
        DateTime fromDate,
        DateTime toDate)
    {
        var purchases = await _context.PurchaseInvoices
            .AsNoTracking()
            .Where(invoice =>
                invoice.Status == PurchaseInvoiceStatus.Confirmed &&
                invoice.InvoiceDate >= fromDate &&
                invoice.InvoiceDate < toDate)
            .GroupBy(invoice => 1)
            .Select(group => new DashboardInvoiceAggregate
            {
                InvoiceCount = group.Count(),
                TotalAmountUsd = group.Sum(invoice => invoice.TotalAmountUsd),
                TotalAmountAfn = group.Sum(invoice => invoice.TotalAmountAfn)
            })
            .FirstOrDefaultAsync();

        return purchases ?? new DashboardInvoiceAggregate();
    }

    public async Task<DashboardInventoryAggregate> GetInventorySummaryAsync()
    {
        var activeProducts = await _context.Products
            .AsNoTracking()
            .Where(product => product.IsActive)
            .GroupBy(product => 1)
            .Select(group => new
            {
                ActiveProducts = group.Count(),
                ProductsInStock = group.Count(product => product.QuantityInStock > 0),
                ProductsWithZeroStock = group.Count(product => product.QuantityInStock <= 0)
            })
            .FirstOrDefaultAsync();

        return activeProducts == null
            ? new DashboardInventoryAggregate()
            : new DashboardInventoryAggregate
            {
                ActiveProducts = activeProducts.ActiveProducts,
                ProductsInStock = activeProducts.ProductsInStock,
                ProductsWithZeroStock = activeProducts.ProductsWithZeroStock
            };
    }

    public async Task<DashboardEmployeeAggregate> GetEmployeeSummaryAsync()
    {
        var employees = await _context.Employees
            .AsNoTracking()
            .GroupBy(employee => 1)
            .Select(group => new DashboardEmployeeAggregate
            {
                ActiveEmployees = group.Count(employee => employee.IsActive),
                InactiveEmployees = group.Count(employee => !employee.IsActive)
            })
            .FirstOrDefaultAsync();

        return employees ?? new DashboardEmployeeAggregate();
    }

    public async Task<List<DashboardActivityResponse>> GetRecentActivitiesAsync(int perTypeLimit)
    {
        var sales = await _context.SalesInvoices
            .AsNoTracking()
            .OrderByDescending(invoice => invoice.CreatedAt)
            .Take(perTypeLimit)
            .Select(invoice => new DashboardActivityResponse
            {
                ActivityType = "SalesInvoice",
                Reference = invoice.InvoiceNumber,
                CounterpartyName = invoice.Customer == null
                    ? null
                    : invoice.Customer.CustomerName,
                Amount = invoice.TotalAmount,
                CurrencyCode = invoice.Currency == null
                    ? null
                    : invoice.Currency.CurrencyCode,
                AmountUsd = invoice.TotalAmountUsd,
                AmountAfn = invoice.TotalAmountAfn,
                Date = invoice.InvoiceDate,
                Status = invoice.Status == InvoiceStatus.Confirmed
                    ? "Confirmed"
                    : invoice.Status == InvoiceStatus.Cancelled
                        ? "Cancelled"
                        : "Draft",
                CreatedAt = invoice.CreatedAt
            })
            .ToListAsync();

        var purchases = await _context.PurchaseInvoices
            .AsNoTracking()
            .OrderByDescending(invoice => invoice.CreatedAt)
            .Take(perTypeLimit)
            .Select(invoice => new DashboardActivityResponse
            {
                ActivityType = "PurchaseInvoice",
                Reference = invoice.InvoiceNumber,
                CounterpartyName = invoice.Supplier == null
                    ? null
                    : invoice.Supplier.SupplierName,
                Amount = invoice.TotalAmount,
                CurrencyCode = invoice.Currency == null
                    ? null
                    : invoice.Currency.CurrencyCode,
                AmountUsd = invoice.TotalAmountUsd,
                AmountAfn = invoice.TotalAmountAfn,
                Date = invoice.InvoiceDate,
                Status = invoice.Status == PurchaseInvoiceStatus.Confirmed
                    ? "Confirmed"
                    : invoice.Status == PurchaseInvoiceStatus.Cancelled
                        ? "Cancelled"
                        : "Draft",
                CreatedAt = invoice.CreatedAt
            })
            .ToListAsync();

        var customerPayments = await _context.CustomerPayments
            .AsNoTracking()
            .OrderByDescending(payment => payment.CreatedAt)
            .Take(perTypeLimit)
            .Select(payment => new DashboardActivityResponse
            {
                ActivityType = "CustomerPayment",
                Reference = payment.ReferenceNumber,
                CounterpartyName = payment.SalesInvoice == null || payment.SalesInvoice.Customer == null
                    ? null
                    : payment.SalesInvoice.Customer.CustomerName,
                Amount = payment.Amount,
                CurrencyCode = payment.Currency == null
                    ? null
                    : payment.Currency.CurrencyCode,
                AmountUsd = payment.AmountUsd,
                AmountAfn = payment.AmountAfn,
                Date = payment.PaymentDate,
                Status = "Paid",
                CreatedAt = payment.CreatedAt
            })
            .ToListAsync();

        var supplierPayments = await _context.SupplierPayments
            .AsNoTracking()
            .OrderByDescending(payment => payment.CreatedAt)
            .Take(perTypeLimit)
            .Select(payment => new DashboardActivityResponse
            {
                ActivityType = "SupplierPayment",
                Reference = payment.ReferenceNumber,
                CounterpartyName = payment.Supplier == null
                    ? null
                    : payment.Supplier.SupplierName,
                Amount = payment.Amount,
                CurrencyCode = payment.Currency == null
                    ? null
                    : payment.Currency.CurrencyCode,
                AmountUsd = payment.AmountUsd,
                AmountAfn = payment.AmountAfn,
                Date = payment.PaymentDate,
                Status = "Paid",
                CreatedAt = payment.CreatedAt
            })
            .ToListAsync();

        return sales
            .Concat(purchases)
            .Concat(customerPayments)
            .Concat(supplierPayments)
            .OrderByDescending(activity => activity.CreatedAt)
            .Take(perTypeLimit)
            .ToList();
    }
}
