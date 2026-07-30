using Microsoft.EntityFrameworkCore;
using NucleoInventario.Api.Contracts;
using NucleoInventario.Api.Data;
using NucleoInventario.Api.Domain;
using NucleoInventario.Api.Services;
using Xunit;

namespace NucleoInventario.Api.Tests;

public sealed class InventoryServiceTests
{
    [Fact]
    public async Task CreateProduct_NormalizesSkuAndReturnsProduct()
    {
        await using var db = CreateDatabase();
        var category = new Category { Name = "Insumos" };
        db.Categories.Add(category);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var service = new InventoryService(db);

        var result = await service.CreateProductAsync(
            new CreateProductRequest("Guantes", "  ins-001 ", 4990, 10, 3, category.Id),
            TestContext.Current.CancellationToken);

        Assert.Equal("INS-001", result.Sku);
        Assert.Equal(10, result.Stock);
        Assert.False(result.IsLowStock);
        Assert.Single(db.StockMovements);
    }

    [Fact]
    public async Task RegisterMovement_RejectsExitGreaterThanAvailableStock()
    {
        await using var db = CreateDatabase();
        var category = new Category { Name = "Repuestos" };
        var product = new Product
        {
            Name = "Filtro",
            Sku = "REP-001",
            Stock = 2,
            MinimumStock = 1,
            UnitPrice = 8000,
            Category = category,
            CategoryId = category.Id
        };
        db.Add(product);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var service = new InventoryService(db);

        var action = () => service.RegisterMovementAsync(
            product.Id,
            new StockMovementRequest(MovementType.Exit, 3, "Venta"),
            TestContext.Current.CancellationToken);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(action);
        Assert.Equal("La salida supera el stock disponible.", exception.Message);
    }

    [Fact]
    public async Task GetDashboard_CalculatesInventoryMetrics()
    {
        await using var db = CreateDatabase();
        var category = new Category { Name = "Herramientas" };
        db.Products.AddRange(
            NewProduct("Taladro", "HER-001", 100_000, 2, 1, category),
            NewProduct("Broca", "HER-002", 5_000, 1, 2, category));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        var service = new InventoryService(db);

        var result = await service.GetDashboardAsync(TestContext.Current.CancellationToken);

        Assert.Equal(2, result.TotalProducts);
        Assert.Equal(1, result.LowStockProducts);
        Assert.Equal(205_000, result.InventoryValue);
        Assert.Equal(3, result.UnitsInStock);
    }

    private static InventoryDbContext CreateDatabase()
    {
        var options = new DbContextOptionsBuilder<InventoryDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new InventoryDbContext(options);
    }

    private static Product NewProduct(
        string name,
        string sku,
        decimal price,
        int stock,
        int minimumStock,
        Category category) => new()
        {
            Name = name,
            Sku = sku,
            UnitPrice = price,
            Stock = stock,
            MinimumStock = minimumStock,
            Category = category,
            CategoryId = category.Id
        };
}
