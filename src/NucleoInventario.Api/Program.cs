using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using NucleoInventario.Api.Contracts;
using NucleoInventario.Api.Data;
using NucleoInventario.Api.Domain;
using NucleoInventario.Api.Services;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("InventoryDb")
    ?? throw new InvalidOperationException("ConnectionStrings:InventoryDb no está configurada.");

builder.Services.AddDbContext<InventoryDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddScoped<InventoryService>();
builder.Services.AddSingleton<TokenService>();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddEndpointsApiExplorer();
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? ["http://localhost:3000", "http://localhost:5173"];
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod());
});
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Núcleo Inventario API",
        Version = "v1",
        Description = "API REST para productos, movimientos de stock y métricas de inventario."
    });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header
    });
});

var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("Jwt:Key no está configurada.");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });
builder.Services.AddAuthorization();

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors();
app.UseSwagger();
app.UseSwaggerUI();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/", () => Results.Ok(new
{
    service = "Núcleo Inventario API",
    version = "v1",
    documentation = "/swagger"
})).AllowAnonymous();

app.MapPost("/api/auth/login", (LoginRequest request, IConfiguration config, TokenService tokens) =>
{
    var expectedEmail = config["Admin:Email"];
    var expectedPassword = config["Admin:Password"];
    if (!string.Equals(request.Email, expectedEmail, StringComparison.OrdinalIgnoreCase) ||
        request.Password != expectedPassword)
        return Results.Unauthorized();

    var (token, expiresAt) = tokens.Create(request.Email);
    return Results.Ok(new TokenResponse(token, expiresAt));
}).AllowAnonymous();

var products = app.MapGroup("/api/products").RequireAuthorization();
products.MapGet("/", async (
    string? search,
    Guid? categoryId,
    bool lowStockOnly,
    InventoryService service,
    CancellationToken ct) =>
    Results.Ok(await service.GetProductsAsync(search, categoryId, lowStockOnly, ct)));
products.MapGet("/{id:guid}", async (Guid id, InventoryService service, CancellationToken ct) =>
    await service.GetProductAsync(id, ct) is { } product
        ? Results.Ok(product)
        : Results.NotFound());
products.MapPost("/", async (CreateProductRequest request, InventoryService service, CancellationToken ct) =>
{
    try
    {
        var product = await service.CreateProductAsync(request, ct);
        return Results.Created($"/api/products/{product.Id}", product);
    }
    catch (Exception exception) when (exception is InvalidOperationException or KeyNotFoundException)
    {
        return Results.BadRequest(new { error = exception.Message });
    }
});
products.MapPut("/{id:guid}", async (
    Guid id,
    UpdateProductRequest request,
    InventoryService service,
    CancellationToken ct) =>
{
    try
    {
        return Results.Ok(await service.UpdateProductAsync(id, request, ct));
    }
    catch (KeyNotFoundException exception)
    {
        return Results.NotFound(new { error = exception.Message });
    }
});
products.MapPost("/{id:guid}/movements", async (
    Guid id,
    StockMovementRequest request,
    InventoryService service,
    CancellationToken ct) =>
{
    try
    {
        return Results.Ok(await service.RegisterMovementAsync(id, request, ct));
    }
    catch (KeyNotFoundException exception)
    {
        return Results.NotFound(new { error = exception.Message });
    }
    catch (Exception exception) when (exception is InvalidOperationException or ArgumentException)
    {
        return Results.BadRequest(new { error = exception.Message });
    }
});

app.MapGet("/api/dashboard", async (InventoryService service, CancellationToken ct) =>
    Results.Ok(await service.GetDashboardAsync(ct))).RequireAuthorization();

app.MapGet("/api/categories", async (InventoryDbContext db, CancellationToken ct) =>
    Results.Ok(await db.Categories.AsNoTracking().OrderBy(x => x.Name).ToListAsync(ct)))
    .RequireAuthorization();

await SeedDatabaseAsync(app.Services);
app.Run();

static async Task SeedDatabaseAsync(IServiceProvider services)
{
    await using var scope = services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
    await db.Database.EnsureCreatedAsync();
    if (await db.Categories.AnyAsync())
        return;

    db.Categories.AddRange(
        new Category { Name = "Herramientas" },
        new Category { Name = "Repuestos" },
        new Category { Name = "Insumos" });
    await db.SaveChangesAsync();
}

public partial class Program;
