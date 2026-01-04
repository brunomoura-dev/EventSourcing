using System.Text.Json.Serialization;
using OrderHub.Domain.Contracts;

namespace OrderHub.Domain.Model.Events;

public sealed record OrderCreatedEvent : INotification
{
    [JsonIgnore]
    public string KeyId => OrderId.ToString();

    public long OrderId { get; set; }
}