namespace OrderFlow.Contracts;

/// <summary>What every event in the order flow has in common.</summary>
public interface IOrderEvent
{
    /// <summary>Unique per event. Consumers use it to recognise an event they already handled.</summary>
    Guid EventId { get; }

    /// <summary>Also the Kafka message key, so events for one order stay in sequence.</summary>
    Guid OrderId { get; }

    DateTimeOffset OccurredAt { get; }
}
