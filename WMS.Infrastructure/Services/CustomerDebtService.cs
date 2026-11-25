using WMS.Core.DTOs;
using WMS.Core.Enums;
using WMS.Core.Interfaces.Repositories;
using WMS.Core.Interfaces.Services;

namespace WMS.Infrastructure.Services;

public class CustomerDebtService : ICustomerDebtService
{
    private readonly ICustomerDebtRepository _debtRepository;

    public CustomerDebtService(ICustomerDebtRepository debtRepository)
    {
        _debtRepository = debtRepository;
    }

    public Task<List<CustomerDebtSummaryResponse>> GetAllAsync()
    {
        return _debtRepository.GetAllSummariesAsync();
    }

    public async Task<byte[]> ExportAsync()
    {
        var summaries = await GetAllAsync();
        var headers = new[]
        {
            "CustomerName", "ConfirmedInvoiceCount", "TotalInvoiceAmountUsd",
            "TotalInvoiceAmountAfn", "TotalPaidAmountUsd", "TotalPaidAmountAfn",
            "TotalRemainingDebtUsd", "TotalRemainingDebtAfn", "UnpaidInvoiceCount",
            "PartiallyPaidInvoiceCount", "FullyPaidInvoiceCount"
        };
        var rows = summaries.Select(summary => (IReadOnlyList<object?>)[
            summary.CustomerName,
            summary.ConfirmedInvoiceCount,
            summary.TotalInvoiceAmountUsd,
            summary.TotalInvoiceAmountAfn,
            summary.TotalPaidAmountUsd,
            summary.TotalPaidAmountAfn,
            summary.TotalRemainingDebtUsd,
            summary.TotalRemainingDebtAfn,
            summary.UnpaidInvoiceCount,
            summary.PartiallyPaidInvoiceCount,
            summary.FullyPaidInvoiceCount
        ]);

        return ExcelExportBuilder.Create(
            "Customer Debts", headers, rows,
            moneyColumns: [3, 4, 5, 6, 7, 8]);
    }

    public Task<CustomerDebtSummaryResponse?> GetByCustomerAsync(Guid customerId)
    {
        return _debtRepository.GetSummaryAsync(customerId);
    }

    public async Task<List<CustomerDebtInvoiceResponse>?> GetInvoicesAsync(
        Guid customerId,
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

        if (!await _debtRepository.CustomerExistsAsync(customerId))
            return null;

        var invoices = await _debtRepository.GetCustomerInvoicesAsync(
            customerId,
            fromDate,
            toDate,
            paymentStatus);

        return invoices.Select(invoice =>
        {
            var paymentStatusValue = invoice.PaidAmount <= 0
                ? PaymentStatus.Unpaid
                : invoice.PaidAmount >= invoice.TotalAmount
                    ? PaymentStatus.Paid
                    : PaymentStatus.PartiallyPaid;

            return new CustomerDebtInvoiceResponse
            {
                SalesInvoiceId = invoice.SalesInvoiceId,
                InvoiceNumber = invoice.InvoiceNumber,
                CustomerId = invoice.CustomerId,
                InvoiceDate = invoice.InvoiceDate,
                CurrencyId = invoice.CurrencyId,
                CurrencyCode = invoice.Currency?.CurrencyCode,
                TotalAmount = invoice.TotalAmount,
                PaidAmount = invoice.PaidAmount,
                RemainingAmount = invoice.TotalAmount - invoice.PaidAmount,
                TotalAmountUsd = invoice.TotalAmountUsd,
                TotalAmountAfn = invoice.TotalAmountAfn,
                PaidAmountUsd = invoice.PaidAmountUsd,
                PaidAmountAfn = invoice.PaidAmountAfn,
                RemainingAmountUsd = Math.Max(
                    invoice.TotalAmountUsd - invoice.PaidAmountUsd, 0m),
                RemainingAmountAfn = Math.Max(
                    invoice.TotalAmountAfn - invoice.PaidAmountAfn, 0m),
                PaymentStatus = paymentStatusValue.ToString(),
                InvoiceStatus = invoice.Status.ToString()
            };
        }).ToList();
    }
}
