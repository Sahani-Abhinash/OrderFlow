using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OrderService.Data;
using OrderService.Domain;
using OrderService.Messaging;

namespace OrderService.Endpoints;

public record CreateOrderRequest(Guid ProductId, int Quantity);

public record OrderResponse(Guid Id, Guid ProductId, int Quantity, string Status, DateTimeOffset CreatedAt)
{
    public static OrderResponse From(Order order) =>
        new(order.Id, order.ProductId, order.Quantity, order.Status.ToString(), order.CreatedAt);
}

public static class OrderEndpoints
{
    public static void MapOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var orders = app.MapGroup("/orders");

        orders.MapPost("/", CreateOrder);
        orders.MapGet("/", GetRecentOrders);
        orders.MapGet("/{id:guid}", GetOrder);
    }

    private static async Task<Results<Created<OrderResponse>, ValidationProblem>> CreateOrder(
        CreateOrderRequest request, OrdersDbContext db, OrderEventPublisher publisher,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.ProductId == Guid.Empty)
            errors["productId"] = ["A product is required."];
        if (request.Quantity <= 0)
            errors["quantity"] = ["Quantity must be at least 1."];
        if (errors.Count > 0)
            return TypedResults.ValidationProblem(errors);

        var order = new Order(request.ProductId, request.Quantity);
        db.Orders.Add(order);
        await db.SaveChangesAsync(cancellationToken);

        // Known gap: if Kafka is down here, the order is saved but the event is lost.
        // The outbox pattern (task 1.13) closes it.
        await publisher.PublishOrderPlacedAsync(order);

        return TypedResults.Created($"/orders/{order.Id}", OrderResponse.From(order));
    }

    // Always limited: a list without a maximum gets slower with every order
    private static async Task<Ok<List<OrderResponse>>> GetRecentOrders(
        OrdersDbContext db, CancellationToken cancellationToken)
    {
        var orders = await db.Orders.AsNoTracking()
            .OrderByDescending(o => o.CreatedAt)
            .Take(50)
            .ToListAsync(cancellationToken);

        return TypedResults.Ok(orders.Select(OrderResponse.From).ToList());
    }

    private static async Task<Results<Ok<OrderResponse>, NotFound>> GetOrder(
        Guid id, OrdersDbContext db, CancellationToken cancellationToken)
    {
        var order = await db.Orders.AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

        return order is null ? TypedResults.NotFound() : TypedResults.Ok(OrderResponse.From(order));
    }
}
