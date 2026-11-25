
using Microsoft.EntityFrameworkCore;
using WMS.Core.DTOs;
using WMS.Core.Entities;
using WMS.Core.Enums;
using WMS.Core.Exceptions;
using WMS.Core.Interfaces.Repositories;
using WMS.Core.Interfaces.Services;

namespace WMS.Infrastructure.Services;

public class StockService : IStockService
{
    private readonly IStockMovementRepository _movementRepository;
    private readonly IProductRepository _productRepository;

    public StockService(
        IStockMovementRepository movementRepository,
        IProductRepository productRepository)
    {
        _movementRepository = movementRepository;
        _productRepository = productRepository;
    }

    // Changes the product balance and adds its history.
    // Does not save: the calling service saves everything together.
    public async Task RecordMovementAsync(
        Product product,
        StockMovementType type,
        decimal quantityChange,
        string? reference = null,
        string? note = null)
    {
        if (quantityChange == 0)
            throw new BusinessRuleException(
                "Stock movement quantity cannot be zero.");

        decimal before = product.QuantityInStock;
        decimal after = before + quantityChange;

        if (after < 0)
            throw new BusinessRuleException(
                $"Insufficient stock for '{product.ProductName}'.");

        product.QuantityInStock = after;
        product.UpdatedAt = DateTime.UtcNow;

        var movement = new StockMovement
        {
            StockMovementId = Guid.NewGuid(),
            ProductId = product.ProductId,
            Product = product,
            Type = type,
            QuantityChange = quantityChange,
            QuantityBefore = before,
            QuantityAfter = after,
            Reference = reference,
            Note = note,
            CreatedAt = DateTime.UtcNow
        };

        await _movementRepository.AddAsync(movement);
    }

    // Receive goods into the warehouse.
    public async Task StockInAsync(StockInRequest request)
    {
        if (request.Quantity <= 0)
            throw new ArgumentException(
                "Stock-in quantity must be greater than zero.");

        var product =
            await _productRepository.GetByIdAsync(request.ProductId);

        if (product == null || !product.IsActive)
            throw new ArgumentException(
                "Product does not exist or is inactive.");

        await RecordMovementAsync(
            product,
            StockMovementType.StockIn,
            request.Quantity,
            request.Reference,
            request.Note ?? "Goods received.");

        await _productRepository.SaveChangesAsync();
    }

    // Remove goods from the warehouse.
    public async Task StockOutAsync(StockOutRequest request)
    {
        if (request.Quantity <= 0)
            throw new ArgumentException(
                "Stock-out quantity must be greater than zero.");

        var product =
            await _productRepository.GetByIdAsync(request.ProductId);

        if (product == null || !product.IsActive)
            throw new ArgumentException(
                "Product does not exist or is inactive.");

        await RecordMovementAsync(
            product,
            StockMovementType.StockOut,
            -request.Quantity,
            request.Reference,
            request.Note ?? "Goods removed from stock.");

        try
        {
            await _productRepository.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new BusinessRuleException(
                "The product stock was changed by someone else. " +
                "Please reload and try again.");
        }
    }

    // Correct the stock after counting, damage or loss.
    public async Task AdjustAsync(StockAdjustmentRequest request)
    {
        if (request.QuantityChange == 0)
            throw new ArgumentException(
                "Adjustment quantity cannot be zero.");

        if (string.IsNullOrWhiteSpace(request.Note))
            throw new ArgumentException(
                "Please provide a reason for the adjustment.");

        var product =
            await _productRepository.GetByIdAsync(request.ProductId);

        if (product == null || !product.IsActive)
            throw new ArgumentException(
                "Product does not exist or is inactive.");

        await RecordMovementAsync(
            product,
            StockMovementType.Adjustment,
            request.QuantityChange,
            null,
            request.Note);

        await _productRepository.SaveChangesAsync();
    }

    // Get stock movement history.
    public async Task<List<StockMovementResponse>> GetMovementsAsync(
        Guid? productId)
    {
        var movements =
            await _movementRepository.GetMovementsAsync(productId);

        return movements.Select(m => new StockMovementResponse
        {
            StockMovementId = m.StockMovementId,
            ProductId = m.ProductId,
            ProductName = m.Product?.ProductName,
            Type = m.Type.ToString(),
            QuantityChange = m.QuantityChange,
            QuantityBefore = m.QuantityBefore,
            QuantityAfter = m.QuantityAfter,
            Reference = m.Reference,
            Note = m.Note,
            CreatedAt = m.CreatedAt
        }).ToList();
    }

    // Get the current stock balance of one product.
    public async Task<StockBalanceResponse?> GetBalanceAsync(Guid productId)
    {
        var product =
            await _productRepository.GetByIdAsync(productId);

        if (product == null || !product.IsActive)
            return null;

        return new StockBalanceResponse
        {
            ProductId = product.ProductId,
            ProductName = product.ProductName,
            QuantityInStock = product.QuantityInStock
        };
    }

    public async Task<byte[]> ExportInventoryAsync()
    {
        var products = await _productRepository.GetInventoryExportRowsAsync();
        var headers = new[]
        {
            "ProductName", "CategoryName", "UnitName", "QuantityInStock",
            "PurchasePrice", "SellingPrice", "CurrencyCode", "IsActive"
        };
        var rows = products.Select(product => (IReadOnlyList<object?>)[
            product.ProductName,
            product.CategoryName,
            product.UnitName,
            product.QuantityInStock,
            product.PurchasePrice,
            product.SellingPrice,
            product.CurrencyCode,
            product.IsActive ? "Active" : "Inactive"
        ]);

        return ExcelExportBuilder.Create(
            "Inventory", headers, rows, moneyColumns: [5, 6]);
    }
}
