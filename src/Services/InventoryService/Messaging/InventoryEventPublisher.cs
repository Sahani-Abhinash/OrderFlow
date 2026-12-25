using System.Text;
using System.Text.Json;
using Confluent.Kafka;
using OrderFlow.Contracts;

namespace InventoryService.Messaging;

// Registered as a singleton: a producer is expensive to create and safe to share
public sealed class InventoryEventPublisher : IDisposable
{
    private readonly IProducer<string, string> _producer;

    public InventoryEventPublisher(IConfiguration configuration)
    {
        var config = new ProducerConfig
        {
            BootstrapServers = configuration["Kafka:BootstrapServers"]
                ?? throw new InvalidOperationException("Setting 'Kafka:BootstrapServers' is not set."),
            Acks = Acks.All,
            EnableIdempotence = true,
            MessageTimeoutMs = 5000
        };
        _producer = new ProducerBuilder<string, string>(config).Build();
    }

    // Throws if Kafka does not accept the event, so the caller can undo its work
    public Task PublishAsync<TEvent>(TEvent inventoryEvent) where TEvent : IOrderEvent =>
        _producer.ProduceAsync(Topics.Inventory, new Message<string, string>
        {
            Key = inventoryEvent.OrderId.ToString(),
            Value = JsonSerializer.Serialize(inventoryEvent, JsonSerializerOptions.Web),
            Headers = new Headers
            {
                { EventHeaders.EventType, Encoding.UTF8.GetBytes(typeof(TEvent).Name) }
            }
        });

    public void Dispose() => _producer.Dispose();
}
