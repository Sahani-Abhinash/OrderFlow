using System.Text;
using System.Text.Json;
using Confluent.Kafka;
using OrderFlow.Contracts;

namespace InventoryService.Messaging;

// Runs in the background for as long as the service runs
public class OrderPlacedConsumer(
    IConfiguration configuration,
    IServiceScopeFactory scopeFactory,
    ILogger<OrderPlacedConsumer> logger) : BackgroundService
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var config = new ConsumerConfig
        {
            BootstrapServers = configuration["Kafka:BootstrapServers"]
                ?? throw new InvalidOperationException("Setting 'Kafka:BootstrapServers' is not set."),
            GroupId = "inventory-service",
            // A new group starts with the oldest message, so no order is missed
            AutoOffsetReset = AutoOffsetReset.Earliest,
            // We commit the offset ourselves, after the work is done
            EnableAutoCommit = false
        };

        using var consumer = new ConsumerBuilder<string, string>(config).Build();
        consumer.Subscribe(Topics.Orders);

        try
        {
            while (!stoppingToken.IsCancellationRequested)
                await ProcessNextAsync(consumer, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The service is shutting down
        }
        finally
        {
            // Leave the group properly, so another instance can take over straight away
            consumer.Close();
        }
    }

    private async Task ProcessNextAsync(IConsumer<string, string> consumer, CancellationToken stoppingToken)
    {
        ConsumeResult<string, string> message;
        try
        {
            message = consumer.Consume(stoppingToken);
        }
        catch (ConsumeException ex)
        {
            logger.LogError(ex, "Could not read from Kafka, trying again");
            await Task.Delay(RetryDelay, stoppingToken);
            return;
        }

        try
        {
            if (TryRead(message, out var order))
            {
                // A DbContext is short-lived, so each message gets its own scope
                using var scope = scopeFactory.CreateScope();
                var handler = scope.ServiceProvider.GetRequiredService<OrderPlacedHandler>();
                await handler.HandleAsync(order, stoppingToken);
            }

            consumer.Commit(message);
        }
        catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
        {
            // Usually temporary, such as the database being down. Go back and read the message again
            logger.LogError(ex, "Could not process message at {Position}, trying again", message.TopicPartitionOffset);
            consumer.Seek(message.TopicPartitionOffset);
            await Task.Delay(RetryDelay, stoppingToken);
        }
    }

    // A message that can never be processed is logged and skipped, or it would block the ones behind it
    private bool TryRead(ConsumeResult<string, string> message, out OrderPlaced order)
    {
        order = null!;

        if (message.Message.Headers is null
            || !message.Message.Headers.TryGetLastBytes(EventHeaders.EventType, out var type)
            || Encoding.UTF8.GetString(type) != nameof(OrderPlaced))
        {
            logger.LogWarning("Skipped message at {Position}: not an OrderPlaced event", message.TopicPartitionOffset);
            return false;
        }

        try
        {
            var value = JsonSerializer.Deserialize<OrderPlaced>(message.Message.Value, JsonSerializerOptions.Web);
            if (value is { Quantity: > 0 } && value.OrderId != Guid.Empty && value.ProductId != Guid.Empty)
            {
                order = value;
                return true;
            }
        }
        catch (Exception ex) when (ex is JsonException or ArgumentNullException)
        {
            // Reported below
        }

        logger.LogError("Skipped message at {Position}: the OrderPlaced event is invalid", message.TopicPartitionOffset);
        return false;
    }
}
