
using Microsoft.AspNetCore.Mvc;
using WMS.Core.DTOs;
using WMS.Core.Interfaces.Services;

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
    public async Task<ActionResult<List<SupplierResponse>>> GetAllSuppliers()
    {
        var suppliers = await _supplierService.GetAllAsync();

        return Ok(suppliers);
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

    // POST: api/Suppliers/{id}/activate
    [HttpPost("{id:guid}/activate")]
    public async Task<IActionResult> ActivateSupplier(Guid id)
    {
        var activated = await _supplierService.ActivateAsync(id);

        if (!activated)
            return NotFound();

        return NoContent();
    }
}
