using Microsoft.Extensions.Logging;
using OrderHub.Domain.Contracts;
using OrderHub.Domain.Model.Events;
using OrderHubPoc.Application.Features.Mediator.Contracts;

namespace OrderHubPoc.Application.Handlers.Payment;

public class PaymentNotificationHandler(IStreamProducer producer, ILogger<PaymentNotificationHandler> logger) 
    : INotificationHandler<PaymentApprovedEvent>,
        INotificationHandler<PaymentRejectedEvent>
{
    public async Task Handle(PaymentApprovedEvent notification, CancellationToken cancellationToken)
    {
        var notified = await producer.SendAsync(nameof(PaymentApprovedEvent), notification, cancellationToken);
        if (!notified)
            logger.LogCritical($"Payment for order {notification.OrderId} could not be notified to the stream.");
            
    }

    public async Task Handle(PaymentRejectedEvent notification, CancellationToken cancellationToken)
    {
        
    }
}