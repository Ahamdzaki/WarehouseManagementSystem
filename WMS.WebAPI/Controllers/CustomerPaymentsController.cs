using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WMS.Core.DTOs;
using WMS.Core.Exceptions;
using WMS.Core.Interfaces.Services;

namespace WMS.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CustomerPaymentsController : ControllerBase
{
    private const string ExcelContentType =
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private readonly ICustomerPaymentService _paymentService;

    public CustomerPaymentsController(ICustomerPaymentService paymentService)
    {
        _paymentService = paymentService;
    }

    [HttpPost]
    public async Task<ActionResult<CustomerPaymentResponse>> Create(
        CreateCustomerPaymentRequest request)
    {
        try
        {
            var payment = await _paymentService.CreateAsync(request);
            if (payment == null)
                return NotFound(new { message = "Sales invoice does not exist." });

            return CreatedAtAction(
                nameof(GetById),
                new { id = payment.CustomerPaymentId },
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
    public async Task<ActionResult<List<CustomerPaymentResponse>>> GetAll(
        [FromQuery] Guid? customerId,
        [FromQuery] Guid? salesInvoiceId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate)
    {
        try
        {
            return Ok(await _paymentService.GetAllAsync(
                customerId, salesInvoiceId, fromDate, toDate));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CustomerPaymentResponse>> GetById(Guid id)
    {
        var payment = await _paymentService.GetByIdAsync(id);
        return payment == null ? NotFound() : Ok(payment);
    }

    [HttpGet("customer/{customerId:guid}")]
    public async Task<ActionResult<List<CustomerPaymentResponse>>> GetByCustomer(
        Guid customerId)
    {
        var payments = await _paymentService.GetByCustomerAsync(customerId);
        return payments == null ? NotFound() : Ok(payments);
    }

    [HttpGet("invoice/{salesInvoiceId:guid}")]
    public async Task<ActionResult<List<CustomerPaymentResponse>>> GetByInvoice(
        Guid salesInvoiceId)
    {
        var payments = await _paymentService.GetByInvoiceAsync(salesInvoiceId);
        return payments == null ? NotFound() : Ok(payments);
    }

    [HttpGet("export")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Export(
        [FromQuery] Guid? customerId,
        [FromQuery] Guid? salesInvoiceId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate)
    {
        try
        {
            var file = await _paymentService.ExportAsync(
                customerId, salesInvoiceId, fromDate, toDate);
            return File(
                file,
                ExcelContentType,
                $"customer-payments-{DateTime.UtcNow:yyyyMMdd-HHmmss}.xlsx");
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
