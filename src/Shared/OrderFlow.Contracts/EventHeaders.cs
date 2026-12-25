namespace OrderFlow.Contracts;

public static class EventHeaders
{
    /// <summary>
    /// Kafka header holding the event name, such as "StockReserved".
    /// A topic can carry several event types, so consumers read this before the message body.
    /// </summary>
    public const string EventType = "event-type";
}
