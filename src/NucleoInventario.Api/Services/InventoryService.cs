using Microsoft.EntityFrameworkCore;
using NucleoInventario.Api.Contracts;
using NucleoInventario.Api.Data;
using NucleoInventario.Api.Domain;

namespace NucleoInventario.Api.Services;

public sealed class InventoryService(InventoryDbContext db)
{
    public async Task<IReadOnlyList<ProductResponse>> GetProductsAsync(
        string? search,
        Guid? categoryId,
        bool lowStockOnly,
        CancellationToken cancellationToken)
    {
        var query = db.Products.AsNoTracking().Include(x => x.Category).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(x => x.Name.ToLower().Contains(term) || x.Sku.ToLower().Contains(term));
        }

        if (categoryId.HasValue)
            query = query.Where(x => x.CategoryId == categoryId);

        if (lowStockOnly)
            query = query.Where(x => x.Stock <= x.MinimumStock);

        return await query
            .OrderBy(x => x.Name)
            .Select(x => ToResponse(x))
            .ToListAsync(cancellationToken);
    }

    public async Task<ProductResponse?> GetProductAsync(Guid id, CancellationToken cancellationToken) =>
        await db.Products.AsNoTracking()
            .Include(x => x.Category)
            .Where(x => x.Id == id)
            .Select(x => ToResponse(x))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<ProductResponse> CreateProductAsync(
        CreateProductRequest request,
        CancellationToken cancellationToken)
    {
        var normalizedSku = request.Sku.Trim().ToUpperInvariant();
        if (await db.Products.AnyAsync(x => x.Sku == normalizedSku, cancellationToken))
            throw new InvalidOperationException("Ya existe un producto con ese SKU.");

        var category = await db.Categories.FindAsync([request.CategoryId], cancellationToken)
            ?? throw new KeyNotFoundException("La categoría indicada no existe.");

        var product = new Product
        {
            Name = request.Name.Trim(),
            Sku = normalizedSku,
            UnitPrice = request.UnitPrice,
            Stock = request.InitialStock,
            MinimumStock = request.MinimumStock,
            CategoryId = category.Id,
            Category = category
        };

        db.Products.Add(product);
        if (request.InitialStock > 0)
        {
            db.StockMovements.Add(new StockMovement
            {
                ProductId = product.Id,
                Type = MovementType.Entry,
                Quantity = request.InitialStock,
                Reason = "Stock inicial"
            });
        }

        await db.SaveChangesAsync(cancellationToken);
        return ToResponse(product);
    }

    public async Task<ProductResponse> UpdateProductAsync(
        Guid id,
        UpdateProductRequest request,
        CancellationToken cancellationToken)
    {
        var product = await db.Products.Include(x => x.Category)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException("El producto no existe.");

        var category = await db.Categories.FindAsync([request.CategoryId], cancellationToken)
            ?? throw new KeyNotFoundException("La categoría indicada no existe.");

        product.Name = request.Name.Trim();
        product.UnitPrice = request.UnitPrice;
        product.MinimumStock = request.MinimumStock;
        product.CategoryId = category.Id;
        product.Category = category;
        product.UpdatedAt = DateTimeOffset.UtcNow;

        await db.SaveChangesAsync(cancellationToken);
        return ToResponse(product);
    }

    public async Task<ProductResponse> RegisterMovementAsync(
        Guid productId,
        StockMovementRequest request,
        CancellationToken cancellationToken)
    {
        var product = await db.Products.Include(x => x.Category)
            .SingleOrDefaultAsync(x => x.Id == productId, cancellationToken)
            ?? throw new KeyNotFoundException("El producto no existe.");

        if (!Enum.IsDefined(request.Type))
            throw new ArgumentException("El tipo de movimiento no es válido.");

        var newStock = request.Type == MovementType.Entry
            ? product.Stock + request.Quantity
            : product.Stock - request.Quantity;

        if (newStock < 0)
            throw new InvalidOperationException("La salida supera el stock disponible.");

        product.Stock = newStock;
        product.UpdatedAt = DateTimeOffset.UtcNow;
        db.StockMovements.Add(new StockMovement
        {
            ProductId = product.Id,
            Type = request.Type,
            Quantity = request.Quantity,
            Reason = request.Reason.Trim()
        });

        await db.SaveChangesAsync(cancellationToken);
        return ToResponse(product);
    }

    public async Task<DashboardResponse> GetDashboardAsync(CancellationToken cancellationToken)
    {
        var products = db.Products.AsNoTracking();
        return new DashboardResponse(
            await products.CountAsync(cancellationToken),
            await products.CountAsync(x => x.Stock <= x.MinimumStock, cancellationToken),
            await products.SumAsync(x => x.UnitPrice * x.Stock, cancellationToken),
            await products.SumAsync(x => x.Stock, cancellationToken));
    }

    private static ProductResponse ToResponse(Product product) => new(
        product.Id,
        product.Name,
        product.Sku,
        product.UnitPrice,
        product.Stock,
        product.MinimumStock,
        product.Stock <= product.MinimumStock,
        product.CategoryId,
        product.Category?.Name ?? string.Empty,
        product.UpdatedAt);
}
