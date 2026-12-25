namespace OrderFlow.Contracts;

/// <summary>Published by Inventory Service when the stock for an order was set aside.</summary>
public record StockReserved(
    Guid EventId,
    Guid OrderId,
    DateTimeOffset OccurredAt) : IOrderEvent;
