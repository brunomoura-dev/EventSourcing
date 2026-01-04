using System.Diagnostics;
using Confluent.Kafka;
using Microsoft.Extensions.Options;
using OrderHub.Domain.Contracts;
using OrderHubPoc.CrossCutting;
using OrderHubPoc.CrossCutting.Options;

namespace OrderHubPoc.Infrastructure.Streams;

public class KafkaProducerContext(IOptions<KafkaOption> options) : IStreamProducer
{
    private static readonly ActivitySource ActivitySource = new("OrderHubPoc.Kafka.Producer");
    public async Task<bool> SendAsync<T>(string streamName, T @event, CancellationToken cancellationToken = default) where T : INotification
    {
        using var activity = ActivitySource.StartActivity(ActivityKind.Producer);
        
        var option = options.Value.GetByStreamName(streamName);
        
        activity?.SetTag("messaging.system", "kafka");
        activity?.SetTag("messaging.destination", option.Topic);
        activity?.SetTag("messaging.operation", "publish");
        
        var producerConfig = new ProducerConfig
        {
            BootstrapServers = option.BootstrapServers,
            ClientId = options.Value.ClientId,
            Acks = Acks.Leader
        };
        using var producer = new ProducerBuilder<string, T>(producerConfig)
            .SetValueSerializer(new JsonSerializer<T>())
            .Build();
        
        var message = new Message<string, T>
        {
            Key = @event.KeyId,
            Value = @event,
            Headers = new Headers
            {
                { "traceparent", System.Text.Encoding.UTF8.GetBytes(Activity.Current?.Id ?? string.Empty) }
            }
        };
        
        var result = await producer.ProduceAsync(option.Topic, message, cancellationToken);
        var isPersisted = result.Status == PersistenceStatus.Persisted;
        if (!isPersisted)
            activity?.SetStatus(ActivityStatusCode.Error, "Message not persisted");
        
        activity?.SetTag("messaging.kafka.partition", result.Partition.Value);
        activity?.SetTag("messaging.kafka.offset", result.Offset.Value);
        activity?.SetTag("messaging.message_id", @event.KeyId);
        activity?.SetTag("messaging.kafka.message_key", result.Key);
        activity?.SetTag("messaging.kafka.persisted", isPersisted);
        
        return isPersisted;
    }
}