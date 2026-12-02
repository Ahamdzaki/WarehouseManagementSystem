
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WMS.Core.DTOs;
using WMS.Core.Interfaces.Services;

using WMS.Infrastructure.Pdf;
using WMS.WebAPI.Helpers;

namespace WMS.WebAPI.Controllers;

[Route("api/[controller]")]
[ApiController]
public class SuppliersController : ControllerBase
{
    private readonly ISupplierService _supplierService;

    public SuppliersController(ISupplierService supplierService)
    {
        _supplierService = supplierService;
    }

    // GET: api/Suppliers
    [HttpGet]
    public async Task<ActionResult<PagedResponse<SupplierResponse>>> GetAllSuppliers(
        [FromQuery] SupplierQueryParameters query)
    {
        try
        {
            return Ok(await _supplierService.GetAllAsync(query));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // GET: api/Suppliers/{id}
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<SupplierResponse>> GetSupplierById(Guid id)
    {
        var supplier = await _supplierService.GetByIdAsync(id);

        if (supplier == null)
            return NotFound();

        return Ok(supplier);
    }

    // POST: api/Suppliers
    [HttpPost]
    public async Task<ActionResult<SupplierResponse>> CreateSupplier(
        CreateSupplierRequest request)
    {
        var created = await _supplierService.CreateAsync(request);

        return CreatedAtAction(
            nameof(GetSupplierById),
            new { id = created.SupplierId },
            created);
    }

    // PUT: api/Suppliers/{id}
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<SupplierResponse>> UpdateSupplier(
        Guid id, UpdateSupplierRequest request)
    {
        var updated = await _supplierService.UpdateAsync(id, request);

        if (updated == null)
            return NotFound();

        return Ok(updated);
    }

    // DELETE: api/Suppliers/{id}
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteSupplier(Guid id)
    {
        var deleted = await _supplierService.DeleteAsync(id);

        if (!deleted)
            return NotFound();

        return NoContent();
    }

    [HttpPost("export/selected")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ExportSelected(
        ExportSelectedSuppliersRequest request)
    {
        try
        {
            var file = await _supplierService.ExportSelectedAsync(request.SupplierIds);
            return ExcelFile(file, "selected");
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("export/current-page")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ExportCurrentPage(
        [FromQuery] SupplierQueryParameters query)
    {
        try
        {
            var file = await _supplierService.ExportCurrentPageAsync(query);
            return ExcelFile(file, "page");
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("export/all")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ExportAll(
        [FromQuery] SupplierQueryParameters query)
    {
        try
        {
            var file = await _supplierService.ExportAllAsync(query);
            return ExcelFile(file, "all");
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    private IActionResult ExcelFile(byte[] file, string exportType) =>
        this.ExcelFile(file, PdfLabels.SuppliersSheet, $"suppliers-{exportType}");
}
