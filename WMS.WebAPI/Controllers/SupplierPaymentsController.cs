using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WMS.Core.DTOs;
using WMS.Core.Exceptions;
using WMS.Core.Interfaces.Services;

namespace WMS.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SupplierPaymentsController : ControllerBase
{
    private const string ExcelContentType =
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private readonly ISupplierPaymentService _paymentService;

    public SupplierPaymentsController(ISupplierPaymentService paymentService)
    {
        _paymentService = paymentService;
    }

    [HttpPost]
    public async Task<ActionResult<SupplierPaymentResponse>> Create(
        CreateSupplierPaymentRequest request)
    {
        try
        {
            var payment = await _paymentService.CreateAsync(request);
            return CreatedAtAction(
                nameof(GetById),
                new { id = payment.SupplierPaymentId },
                payment);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (BusinessRuleException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpGet]
    public async Task<ActionResult<List<SupplierPaymentResponse>>> GetAll(
        [FromQuery] Guid? supplierId,
        [FromQuery] Guid? purchaseInvoiceId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate)
    {
        try
        {
            var payments = await _paymentService.GetAllAsync(
                supplierId,
                purchaseInvoiceId,
                fromDate,
                toDate);
            return Ok(payments);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<SupplierPaymentResponse>> GetById(Guid id)
    {
        var payment = await _paymentService.GetByIdAsync(id);
        return payment == null ? NotFound() : Ok(payment);
    }

    [HttpGet("supplier/{supplierId:guid}")]
    public async Task<ActionResult<List<SupplierPaymentResponse>>> GetBySupplier(
        Guid supplierId)
    {
        var payments = await _paymentService.GetBySupplierAsync(supplierId);
        return payments == null ? NotFound() : Ok(payments);
    }

    [HttpGet("invoice/{purchaseInvoiceId:guid}")]
    public async Task<ActionResult<List<SupplierPaymentResponse>>> GetByInvoice(
        Guid purchaseInvoiceId)
    {
        var payments = await _paymentService.GetByInvoiceAsync(purchaseInvoiceId);
        return payments == null ? NotFound() : Ok(payments);
    }

    [HttpGet("export")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Export(
        [FromQuery] Guid? supplierId,
        [FromQuery] Guid? purchaseInvoiceId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate)
    {
        try
        {
            var file = await _paymentService.ExportAsync(
                supplierId, purchaseInvoiceId, fromDate, toDate);
            return File(
                file,
                ExcelContentType,
                $"supplier-payments-{DateTime.UtcNow:yyyyMMdd-HHmmss}.xlsx");
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
