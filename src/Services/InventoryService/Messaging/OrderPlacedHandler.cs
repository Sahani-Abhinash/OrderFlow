using InventoryService.Data;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Contracts;

namespace InventoryService.Messaging;

public class OrderPlacedHandler(
    InventoryDbContext db,
    InventoryEventPublisher publisher,
    ILogger<OrderPlacedHandler> logger)
{
    public async Task HandleAsync(OrderPlaced order, CancellationToken cancellationToken)
    {
        // If publishing fails, the transaction is rolled back and the message is tried again.
        // Known gap: a crash between publishing and committing sends an event for stock that was
        // never taken. The outbox pattern (task 1.13) closes it.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        // Check and subtract in one SQL statement, so two orders can never take the same item
        var updatedRows = await db.StockItems
            .Where(i => i.ProductId == order.ProductId && i.Available >= order.Quantity)
            .ExecuteUpdateAsync(
                update => update.SetProperty(i => i.Available, i => i.Available - order.Quantity),
                cancellationToken);

        if (updatedRows == 1)
        {
            await publisher.PublishAsync(new StockReserved(
                Guid.CreateVersion7(), order.OrderId, DateTimeOffset.UtcNow));
            logger.LogInformation("Reserved {Quantity} of product {ProductId} for order {OrderId}",
                order.Quantity, order.ProductId, order.OrderId);
        }
        else
        {
            await publisher.PublishAsync(new StockUnavailable(
                Guid.CreateVersion7(), order.OrderId, DateTimeOffset.UtcNow));
            logger.LogWarning("Not enough stock of product {ProductId} for order {OrderId}",
                order.ProductId, order.OrderId);
        }

        await transaction.CommitAsync(cancellationToken);
    }
}
