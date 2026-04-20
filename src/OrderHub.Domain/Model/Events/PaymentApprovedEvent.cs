using System.Text.Json.Serialization;
using OrderHub.Domain.Contracts;

namespace OrderHub.Domain.Model.Events;

public sealed record PaymentApprovedEvent : INotification
{
    [JsonIgnore]
    public string KeyId => OrderId.ToString();
    
    public long PaymentId { get; set; }
    public long OrderId { get; set; }
}