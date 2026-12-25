using Microsoft.EntityFrameworkCore;
using OrderFlow.Contracts;
using OrderService.Data;

namespace OrderService.Messaging;

public class StockResultHandler(OrdersDbContext db, ILogger<StockResultHandler> logger)
{
    public async Task HandleAsync(IOrderEvent stockResult, CancellationToken cancellationToken)
    {
        var order = await db.Orders.FirstOrDefaultAsync(o => o.Id == stockResult.OrderId, cancellationToken);
        if (order is null)
        {
            logger.LogWarning("Received a stock result for unknown order {OrderId}", stockResult.OrderId);
            return;
        }

        var changed = stockResult is StockReserved ? order.Confirm() : order.Reject();
        if (!changed)
        {
            logger.LogWarning("Order {OrderId} is already {Status}, ignored {Event}",
                order.Id, order.Status, stockResult.GetType().Name);
            return;
        }

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Order {OrderId} is now {Status}", order.Id, order.Status);
    }
}
