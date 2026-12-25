using InventoryService.Data;
using InventoryService.Domain;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace InventoryService.Endpoints;

// Available is nullable so a missing value is an error, instead of silently becoming 0
public record SetStockRequest(int? Available);

public record StockResponse(Guid ProductId, int Available);

public static class StockEndpoints
{
    public static void MapStockEndpoints(this IEndpointRouteBuilder app)
    {
        var stock = app.MapGroup("/stock");

        stock.MapPut("/{productId:guid}", SetStock);
        stock.MapGet("/", GetAllStock);
        stock.MapGet("/{productId:guid}", GetStock);
    }

    private static async Task<Results<Ok<StockResponse>, ValidationProblem>> SetStock(
        Guid productId, SetStockRequest request, InventoryDbContext db, CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        if (productId == Guid.Empty)
            errors["productId"] = ["A product is required."];
        if (request.Available is null or < 0)
            errors["available"] = ["Available is required and cannot be negative."];
        if (errors.Count > 0)
            return TypedResults.ValidationProblem(errors);

        var available = request.Available!.Value;
        var item = await db.StockItems.FindAsync([productId], cancellationToken);
        if (item is null)
        {
            item = new StockItem(productId, available);
            db.StockItems.Add(item);
        }
        else
        {
            item.SetAvailable(available);
        }
        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.Ok(new StockResponse(item.ProductId, item.Available));
    }

    private static async Task<Ok<List<StockResponse>>> GetAllStock(
        InventoryDbContext db, CancellationToken cancellationToken) =>
        TypedResults.Ok(await db.StockItems.AsNoTracking()
            .OrderBy(i => i.ProductId)
            .Select(i => new StockResponse(i.ProductId, i.Available))
            .Take(200)
            .ToListAsync(cancellationToken));

    private static async Task<Results<Ok<StockResponse>, NotFound>> GetStock(
        Guid productId, InventoryDbContext db, CancellationToken cancellationToken)
    {
        var item = await db.StockItems.AsNoTracking()
            .FirstOrDefaultAsync(i => i.ProductId == productId, cancellationToken);

        return item is null
            ? TypedResults.NotFound()
            : TypedResults.Ok(new StockResponse(item.ProductId, item.Available));
    }
}
