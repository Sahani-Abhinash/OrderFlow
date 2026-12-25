using InventoryService.Data;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Contracts;

namespace InventoryService.Messaging;

public class OrderPlacedHandler(InventoryDbContext db, ILogger<OrderPlacedHandler> logger)
{
    public async Task HandleAsync(OrderPlaced order, CancellationToken cancellationToken)
    {
        // Check and subtract in one SQL statement, so two orders can never take the same item
        var updatedRows = await db.StockItems
            .Where(i => i.ProductId == order.ProductId && i.Available >= order.Quantity)
            .ExecuteUpdateAsync(
                update => update.SetProperty(i => i.Available, i => i.Available - order.Quantity),
                cancellationToken);

        if (updatedRows == 1)
            logger.LogInformation("Reserved {Quantity} of product {ProductId} for order {OrderId}",
                order.Quantity, order.ProductId, order.OrderId);
        else
            logger.LogWarning("Not enough stock of product {ProductId} for order {OrderId}",
                order.ProductId, order.OrderId);
    }
}
