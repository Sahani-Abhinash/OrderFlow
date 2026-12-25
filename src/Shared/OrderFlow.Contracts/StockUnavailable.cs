namespace OrderFlow.Contracts;

/// <summary>Published by Inventory Service when there was not enough stock for an order.</summary>
public record StockUnavailable(
    Guid EventId,
    Guid OrderId,
    DateTimeOffset OccurredAt) : IOrderEvent;
