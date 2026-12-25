using System.Text;
using Confluent.Kafka;
using Confluent.Kafka.Admin;

namespace OrderFlow.Lab;

public record TopicMessage(int Partition, long Offset, string? Key, string? Type, string? Value, DateTime SentAt);

public record PartitionLag(int Partition, long NextToRead, long End, long Lag);

public record GroupStatus(string Group, int Readers, IReadOnlyList<PartitionLag> Partitions);

// Only looks at Kafka. It never joins a group or commits, so it cannot disturb the services
public class KafkaReader(IConfiguration configuration)
{
    private const int MessagesPerPartition = 20;
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(4);
    private readonly string _servers = configuration["Kafka:BootstrapServers"]!;

    public IReadOnlyList<TopicMessage> ReadLatest(string topic)
    {
        using var consumer = CreateConsumer("orderflow-lab");
        var remaining = new HashSet<int>();
        var start = new List<TopicPartitionOffset>();

        foreach (var partition in GetPartitions(topic))
        {
            var range = consumer.QueryWatermarkOffsets(partition, Timeout);
            if (range.High == range.Low) continue;
            remaining.Add(partition.Partition.Value);
            start.Add(new(partition, Math.Max(range.Low.Value, range.High.Value - MessagesPerPartition)));
        }

        var messages = new List<TopicMessage>();
        if (start.Count == 0) return messages;

        consumer.Assign(start);
        var deadline = DateTime.UtcNow + Timeout;
        while (remaining.Count > 0 && DateTime.UtcNow < deadline)
        {
            var result = consumer.Consume(TimeSpan.FromMilliseconds(200));
            if (result is null) continue;
            if (result.IsPartitionEOF)
            {
                remaining.Remove(result.Partition.Value);
                continue;
            }

            string? type = null;
            if (result.Message.Headers?.TryGetLastBytes(Contracts.EventHeaders.EventType, out var bytes) == true)
                type = Encoding.UTF8.GetString(bytes);
            messages.Add(new(result.Partition.Value, result.Offset.Value, result.Message.Key, type,
                result.Message.Value, result.Message.Timestamp.UtcDateTime));
        }
        return messages.OrderByDescending(m => m.SentAt).ThenByDescending(m => m.Offset).ToList();
    }

    public async Task<GroupStatus> GetGroupAsync(string group, string topic)
    {
        using var admin = CreateAdmin();
        var description = await admin.DescribeConsumerGroupsAsync([group], new() { RequestTimeout = Timeout });

        using var consumer = CreateConsumer(group);
        var partitions = consumer.Committed(GetPartitions(topic), Timeout)
            .Select(committed =>
            {
                var range = consumer.QueryWatermarkOffsets(committed.TopicPartition, Timeout);
                // Nothing committed yet: the service would start with the oldest message
                var next = committed.Offset.IsSpecial ? range.Low.Value : committed.Offset.Value;
                return new PartitionLag(committed.Partition.Value, next, range.High.Value, range.High.Value - next);
            })
            .OrderBy(p => p.Partition).ToList();

        return new GroupStatus(group, description.ConsumerGroupDescriptions[0].Members.Count, partitions);
    }

    public bool IsUp()
    {
        try
        {
            using var admin = CreateAdmin();
            return admin.GetMetadata(TimeSpan.FromSeconds(2)).Brokers.Count > 0;
        }
        catch (KafkaException)
        {
            return false;
        }
    }

    private List<TopicPartition> GetPartitions(string topic)
    {
        using var admin = CreateAdmin();
        return admin.GetMetadata(topic, Timeout).Topics[0].Partitions
            .Select(p => new TopicPartition(topic, p.PartitionId)).ToList();
    }

    private IConsumer<string, string> CreateConsumer(string group) =>
        new ConsumerBuilder<string, string>(new ConsumerConfig
        {
            BootstrapServers = _servers, GroupId = group, EnableAutoCommit = false, EnablePartitionEof = true
        }).SetLogHandler((_, _) => { }).SetErrorHandler((_, _) => { }).Build();

    private IAdminClient CreateAdmin() =>
        new AdminClientBuilder(new AdminClientConfig { BootstrapServers = _servers })
            .SetLogHandler((_, _) => { }).SetErrorHandler((_, _) => { }).Build();
}
