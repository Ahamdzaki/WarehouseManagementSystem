using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WMS.Core.DTOs;
using WMS.Core.Enums;
using WMS.Core.Interfaces.Services;

namespace WMS.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CustomerDebtsController : ControllerBase
{
    private const string ExcelContentType =
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private readonly ICustomerDebtService _debtService;

    public CustomerDebtsController(ICustomerDebtService debtService)
    {
        _debtService = debtService;
    }

    [HttpGet]
    public async Task<ActionResult<List<CustomerDebtSummaryResponse>>> GetAll()
    {
        return Ok(await _debtService.GetAllAsync());
    }

    [HttpGet("{customerId:guid}")]
    public async Task<ActionResult<CustomerDebtSummaryResponse>> GetByCustomer(
        Guid customerId)
    {
        var summary = await _debtService.GetByCustomerAsync(customerId);
        return summary == null ? NotFound() : Ok(summary);
    }

    [HttpGet("export")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Export()
    {
        var file = await _debtService.ExportAsync();
        return File(
            file,
            ExcelContentType,
            $"customer-debts-{DateTime.UtcNow:yyyyMMdd-HHmmss}.xlsx");
    }

    [HttpGet("{customerId:guid}/invoices")]
    public async Task<ActionResult<List<CustomerDebtInvoiceResponse>>> GetInvoices(
        Guid customerId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] PaymentStatus? paymentStatus)
    {
        try
        {
            var invoices = await _debtService.GetInvoicesAsync(
                customerId, fromDate, toDate, paymentStatus);
            return invoices == null ? NotFound() : Ok(invoices);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
