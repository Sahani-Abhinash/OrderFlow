using System.Text;
using System.Text.Json;
using Confluent.Kafka;
using OrderFlow.Contracts;

namespace OrderService.Messaging;

// Runs in the background for as long as the service runs
public class StockResultConsumer(
    IConfiguration configuration,
    IServiceScopeFactory scopeFactory,
    ILogger<StockResultConsumer> logger) : BackgroundService
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var config = new ConsumerConfig
        {
            BootstrapServers = configuration["Kafka:BootstrapServers"]
                ?? throw new InvalidOperationException("Setting 'Kafka:BootstrapServers' is not set."),
            GroupId = "order-service",
            // A new group starts with the oldest message, so no result is missed
            AutoOffsetReset = AutoOffsetReset.Earliest,
            // We commit the offset ourselves, after the work is done
            EnableAutoCommit = false
        };

        using var consumer = new ConsumerBuilder<string, string>(config).Build();
        consumer.Subscribe(Topics.Inventory);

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
            if (TryRead(message, out var stockResult))
            {
                // A DbContext is short-lived, so each message gets its own scope
                using var scope = scopeFactory.CreateScope();
                var handler = scope.ServiceProvider.GetRequiredService<StockResultHandler>();
                await handler.HandleAsync(stockResult, stoppingToken);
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
    private bool TryRead(ConsumeResult<string, string> message, out IOrderEvent stockResult)
    {
        stockResult = null!;

        // This topic carries two event types, and the header says which one this is
        var type = message.Message.Headers is not null
            && message.Message.Headers.TryGetLastBytes(EventHeaders.EventType, out var bytes)
                ? Encoding.UTF8.GetString(bytes)
                : null;

        try
        {
            IOrderEvent? value = type switch
            {
                nameof(StockReserved) =>
                    JsonSerializer.Deserialize<StockReserved>(message.Message.Value, JsonSerializerOptions.Web),
                nameof(StockUnavailable) =>
                    JsonSerializer.Deserialize<StockUnavailable>(message.Message.Value, JsonSerializerOptions.Web),
                _ => null
            };
            if (value is not null && value.OrderId != Guid.Empty)
            {
                stockResult = value;
                return true;
            }
        }
        catch (Exception ex) when (ex is JsonException or ArgumentNullException)
        {
            // Reported below
        }

        logger.LogError("Skipped message at {Position}: not a valid stock result", message.TopicPartitionOffset);
        return false;
    }
}
