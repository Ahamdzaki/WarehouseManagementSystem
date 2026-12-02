using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WMS.Core.DTOs;
using WMS.Core.Enums;
using WMS.Core.Interfaces.Services;

using WMS.Infrastructure.Pdf;
using WMS.WebAPI.Helpers;

namespace WMS.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SupplierDebtsController : ControllerBase
{
    private readonly ISupplierDebtService _debtService;

    public SupplierDebtsController(ISupplierDebtService debtService)
    {
        _debtService = debtService;
    }

    [HttpGet]
    public async Task<ActionResult<List<SupplierDebtSummaryResponse>>> GetAll()
    {
        return Ok(await _debtService.GetAllAsync());
    }

    [HttpGet("{supplierId:guid}")]
    public async Task<ActionResult<SupplierDebtSummaryResponse>> GetBySupplier(
        Guid supplierId)
    {
        var summary = await _debtService.GetBySupplierAsync(supplierId);
        return summary == null ? NotFound() : Ok(summary);
    }

    [HttpGet("export")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Export()
    {
        var file = await _debtService.ExportAsync();
        return this.ExcelFile(file, PdfLabels.SupplierDebtsSheet, "supplier-debts");
    }

    [HttpGet("{supplierId:guid}/invoices")]
    public async Task<ActionResult<List<SupplierDebtInvoiceResponse>>> GetInvoices(
        Guid supplierId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] PaymentStatus? paymentStatus)
    {
        try
        {
            var invoices = await _debtService.GetInvoicesAsync(
                supplierId,
                fromDate,
                toDate,
                paymentStatus);

            return invoices == null ? NotFound() : Ok(invoices);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
