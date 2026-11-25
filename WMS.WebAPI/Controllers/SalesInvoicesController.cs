using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WMS.Core.DTOs;
using WMS.Core.Exceptions;
using WMS.Core.Interfaces.Services;

namespace WMS.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SalesInvoicesController : ControllerBase
{
    private const string PdfContentType = "application/pdf";

    private readonly ISalesInvoiceService _invoiceService;

    public SalesInvoicesController(ISalesInvoiceService invoiceService)
    {
        _invoiceService = invoiceService;
    }

    // GET: api/SalesInvoices
    [HttpGet]
    public async Task<ActionResult<List<SalesInvoiceResponse>>> GetInvoices()
    {
        return Ok(await _invoiceService.GetAllAsync());
    }

    // GET: api/SalesInvoices/{id}
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<SalesInvoiceResponse>> GetInvoice(Guid id)
    {
        var invoice = await _invoiceService.GetByIdAsync(id);

        if (invoice == null)
            return NotFound();

        return Ok(invoice);
    }

    [HttpGet("{id:guid}/pdf")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DownloadPdf(Guid id)
    {
        var download = await _invoiceService.DownloadPdfAsync(id);
        if (download == null)
            return NotFound();

        var safeNumber = new string(download.Value.InvoiceNumber
            .Where(character => char.IsLetterOrDigit(character) || character is '-' or '_')
            .ToArray());
        return File(
            download.Value.Content,
            PdfContentType,
            $"sales-invoice-{safeNumber}.pdf");
    }

    // POST: api/SalesInvoices
    [HttpPost]
    public async Task<ActionResult<SalesInvoiceResponse>> CreateInvoice(
        CreateSalesInvoiceRequest request)
    {
        try
        {
            var created = await _invoiceService.CreateAsync(request);

            return CreatedAtAction(
                nameof(GetInvoice),
                new { id = created.SalesInvoiceId },
                created);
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

    // PUT: api/SalesInvoices/{id}   (draft only)
    [HttpPut("{id:guid}")]
    public Task<ActionResult<SalesInvoiceResponse>> UpdateInvoice(
        Guid id, UpdateSalesInvoiceRequest request)
        => RunAsync(() => _invoiceService.UpdateAsync(id, request));

    // POST: api/SalesInvoices/{id}/confirm
    [HttpPost("{id:guid}/confirm")]
    public Task<ActionResult<SalesInvoiceResponse>> ConfirmInvoice(Guid id)
        => RunAsync(() => _invoiceService.ConfirmAsync(id));

    // POST: api/SalesInvoices/{id}/cancel
    [HttpPost("{id:guid}/cancel")]
    public Task<ActionResult<SalesInvoiceResponse>> CancelInvoice(Guid id)
        => RunAsync(() => _invoiceService.CancelAsync(id));

    // POST: api/SalesInvoices/{id}/payments
    [HttpPost("{id:guid}/payments")]
    public Task<ActionResult<SalesInvoiceResponse>> AddPayment(
        Guid id, AddPaymentRequest request)
        => RunAsync(() => _invoiceService.AddPaymentAsync(id, request));

    // 400 = bad input, 409 = not allowed now, 404 = invoice not found.
    private async Task<ActionResult<SalesInvoiceResponse>> RunAsync(
        Func<Task<SalesInvoiceResponse?>> action)
    {
        try
        {
            var result = await action();

            if (result == null)
                return NotFound();

            return Ok(result);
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
}