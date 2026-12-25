namespace OrderFlow.Contracts;

/// <summary>Published by Order Service when an order is saved as Pending.</summary>
public record OrderPlaced(
    Guid EventId,
    Guid OrderId,
    Guid ProductId,
    int Quantity,
    DateTimeOffset OccurredAt) : IOrderEvent;
