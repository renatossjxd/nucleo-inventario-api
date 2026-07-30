using System.ComponentModel.DataAnnotations;
using NucleoInventario.Api.Domain;

namespace NucleoInventario.Api.Contracts;

public sealed record CreateProductRequest(
    [property: Required, StringLength(120)] string Name,
    [property: Required, StringLength(40)] string Sku,
    [property: Range(0, 999_999_999)] decimal UnitPrice,
    [property: Range(0, int.MaxValue)] int InitialStock,
    [property: Range(0, int.MaxValue)] int MinimumStock,
    Guid CategoryId);

public sealed record UpdateProductRequest(
    [property: Required, StringLength(120)] string Name,
    [property: Range(0, 999_999_999)] decimal UnitPrice,
    [property: Range(0, int.MaxValue)] int MinimumStock,
    Guid CategoryId);

public sealed record StockMovementRequest(
    MovementType Type,
    [property: Range(1, int.MaxValue)] int Quantity,
    [property: Required, StringLength(250)] string Reason);

public sealed record ProductResponse(
    Guid Id,
    string Name,
    string Sku,
    decimal UnitPrice,
    int Stock,
    int MinimumStock,
    bool IsLowStock,
    Guid CategoryId,
    string Category,
    DateTimeOffset UpdatedAt);

public sealed record DashboardResponse(
    int TotalProducts,
    int LowStockProducts,
    decimal InventoryValue,
    int UnitsInStock);

public sealed record LoginRequest(
    [property: Required, EmailAddress] string Email,
    [property: Required] string Password);

public sealed record TokenResponse(string AccessToken, DateTimeOffset ExpiresAt);
