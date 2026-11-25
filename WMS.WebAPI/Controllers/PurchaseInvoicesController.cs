using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WMS.Core.DTOs;
using WMS.Core.Enums;
using WMS.Core.Exceptions;
using WMS.Core.Interfaces.Services;

namespace WMS.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PurchaseInvoicesController : ControllerBase
{
    private const string PdfContentType = "application/pdf";

    private readonly IPurchaseInvoiceService _invoiceService;

    public PurchaseInvoicesController(IPurchaseInvoiceService invoiceService)
    {
        _invoiceService = invoiceService;
    }

    [HttpGet]
    public async Task<ActionResult<List<PurchaseInvoiceResponse>>> GetAll(
        [FromQuery] Guid? supplierId,
        [FromQuery] PurchaseInvoiceStatus? status,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate)
    {
        try
        {
            var invoices = await _invoiceService.GetAllAsync(
                supplierId,
                status,
                fromDate,
                toDate);
            return Ok(invoices);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PurchaseInvoiceResponse>> GetById(Guid id)
    {
        var invoice = await _invoiceService.GetByIdAsync(id);
        return invoice == null ? NotFound() : Ok(invoice);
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
            $"purchase-invoice-{safeNumber}.pdf");
    }

    [HttpGet("{id:guid}/items")]
    public async Task<ActionResult<List<PurchaseInvoiceItemResponse>>> GetItems(Guid id)
    {
        var items = await _invoiceService.GetItemsAsync(id);
        return items == null ? NotFound() : Ok(items);
    }

    [HttpPost]
    public async Task<ActionResult<PurchaseInvoiceResponse>> Create(
        CreatePurchaseInvoiceRequest request)
    {
        try
        {
            var created = await _invoiceService.CreateAsync(request);
            return CreatedAtAction(
                nameof(GetById),
                new { id = created.PurchaseInvoiceId },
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

    [HttpPut("{id:guid}")]
    public Task<ActionResult<PurchaseInvoiceResponse>> Update(
        Guid id,
        UpdatePurchaseInvoiceRequest request)
        => RunAsync(() => _invoiceService.UpdateAsync(id, request));

    [HttpPost("{id:guid}/confirm")]
    public Task<ActionResult<PurchaseInvoiceResponse>> Confirm(Guid id)
        => RunAsync(() => _invoiceService.ConfirmAsync(id));

    [HttpPost("{id:guid}/cancel")]
    public Task<ActionResult<PurchaseInvoiceResponse>> Cancel(Guid id)
        => RunAsync(() => _invoiceService.CancelAsync(id));

    private async Task<ActionResult<PurchaseInvoiceResponse>> RunAsync(
        Func<Task<PurchaseInvoiceResponse?>> action)
    {
        try
        {
            var result = await action();
            return result == null ? NotFound() : Ok(result);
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
