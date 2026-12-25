using System.Text;
using System.Text.Json;
using Confluent.Kafka;
using OrderFlow.Contracts;
using OrderService.Domain;

namespace OrderService.Messaging;

// Registered as a singleton: a producer is expensive to create and safe to share between requests
public sealed class OrderEventPublisher : IDisposable
{
    private readonly IProducer<string, string> _producer;
    private readonly ILogger<OrderEventPublisher> _logger;

    public OrderEventPublisher(IConfiguration configuration, ILogger<OrderEventPublisher> logger)
    {
        _logger = logger;

        var config = new ProducerConfig
        {
            BootstrapServers = configuration["Kafka:BootstrapServers"]
                ?? throw new InvalidOperationException("Setting 'Kafka:BootstrapServers' is not set."),
            // Wait until Kafka has safely stored the message, and don't store it twice on a retry
            Acks = Acks.All,
            EnableIdempotence = true,
            // Give up after 5 seconds. The default is 5 minutes, and the customer is waiting
            MessageTimeoutMs = 5000
        };
        _producer = new ProducerBuilder<string, string>(config).Build();
    }

    public async Task PublishOrderPlacedAsync(Order order)
    {
        var orderPlaced = new OrderPlaced(
            Guid.CreateVersion7(), order.Id, order.ProductId, order.Quantity, order.CreatedAt);

        var message = new Message<string, string>
        {
            Key = orderPlaced.OrderId.ToString(),
            Value = JsonSerializer.Serialize(orderPlaced, JsonSerializerOptions.Web),
            Headers = new Headers
            {
                { EventHeaders.EventType, Encoding.UTF8.GetBytes(nameof(OrderPlaced)) }
            }
        };

        try
        {
            var result = await _producer.ProduceAsync(Topics.Orders, message);
            _logger.LogInformation("Published OrderPlaced for order {OrderId} to partition {Partition}, offset {Offset}",
                order.Id, result.Partition.Value, result.Offset.Value);
        }
        catch (ProduceException<string, string> ex)
        {
            // The order is already saved, so the request still succeeds
            _logger.LogError(ex, "OrderPlaced for order {OrderId} was NOT published", order.Id);
        }
    }

    public void Dispose() => _producer.Dispose();
}
