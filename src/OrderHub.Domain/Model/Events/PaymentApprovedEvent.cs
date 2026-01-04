using OrderHub.Domain.Contracts;

namespace OrderHub.Domain.Model.Events;

public sealed record PaymentApprovedEvent(string KeyId) : INotification
{
    public long PaymentId { get; set; }
    public long OrderId { get; set; }
}