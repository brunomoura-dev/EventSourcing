using Microsoft.Extensions.Logging;
using OrderHub.Domain.Contracts;
using OrderHub.Domain.Model.Events;
using OrderHubPoc.Application.Features.Mediator.Contracts;

namespace OrderHubPoc.Application.Handlers.Order;

public class OrderNotificationHandler(IStreamProducer producer, ILogger<OrderNotificationHandler> logger) 
    : INotificationHandler<OrderCreatedEvent>,
        INotificationHandler<DeliveryCreatedEvent>
{
    public async Task Handle(OrderCreatedEvent notification, CancellationToken cancellationToken)
    {
        var notified = await producer.SendAsync(nameof(OrderCreatedEvent), notification, cancellationToken);
        if (!notified)
            logger.LogCritical($"Order {notification.OrderId} could not be notified to the stream.");
            
    }

    public async Task Handle(DeliveryCreatedEvent notification, CancellationToken cancellationToken)
    {
        var notified = await producer.SendAsync(nameof(DeliveryCreatedEvent), notification, cancellationToken);
        if (!notified)
            logger.LogCritical($"Delivery {notification.DeliveryId} could not be notified to the stream.");
    }
}