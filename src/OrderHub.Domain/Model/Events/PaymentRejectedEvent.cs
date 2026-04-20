using System.Text.Json.Serialization;
using OrderHub.Domain.Contracts;

namespace OrderHub.Domain.Model.Events;

public sealed record PaymentRejectedEvent : INotification
{
    [JsonIgnore]
    public string KeyId => OrderId.ToString();
    
    public long PaymentId { get; set; }
    public long OrderId { get; set; }
}