using System.Diagnostics.CodeAnalysis;

namespace OrderHubPoc.CrossCutting.Options;

[ExcludeFromCodeCoverage]
public sealed record KafkaOption
{
    public KafkaConfiguration OrderConsumer { get; init; } = null!;
    public KafkaConfiguration PaymentConsumer { get; init; } = null!;
    public KafkaConfiguration OrderCreated { get; init; } = null!;
    public KafkaConfiguration DeliveryCreated { get; init; } = null!;
    public KafkaConfiguration PaymentApproved { get; init; } = null!;
    public KafkaConfiguration PaymentRejected { get; init; } = null!;
    
    public string ClientId { get; init; } = Guid.NewGuid().ToString();

    /// <summary>
    /// Name of the stream to get the configuration for is equal to the property name.
    /// </summary>
    /// <param name="streamName"></param>
    /// <returns></returns>
    /// <exception cref="InvalidOperationException"></exception>
    public KafkaConfiguration GetByStreamName(string streamName)
    {
        if(streamName.EndsWith("Event"))
            streamName = streamName.Replace("Event", string.Empty);
        
        var property = GetType().GetProperty(streamName)?.GetValue(this);
        if (property is KafkaConfiguration configProperty)
            return configProperty;
        throw new InvalidOperationException($"Kafka configuration for stream '{streamName}' not found.");
    }
}

[ExcludeFromCodeCoverage]
public sealed record KafkaConfiguration(string BootstrapServers, string Topic)
{
    public KafkaConfiguration Fallback { get; init; } = null!;
    public string GroupId { get; init; } = Guid.NewGuid().ToString();
}