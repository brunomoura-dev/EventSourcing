using OrderHub.Domain.Contracts;

namespace OrderHub.Domain.Model.Events;

public sealed record DeliveryCreatedEvent(string KeyId) : INotification
{
    public long DeliveryId { get; set; }
}