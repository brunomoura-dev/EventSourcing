using Marten;
using OrderHub.Domain.Model.Events;
using OrderHubPoc.Application.Features.Mediator.Contracts;
using OrderHubPoc.Application.Handlers.Payment.Request;

namespace OrderHubPoc.Application.Handlers.Payment;

public class PaymentRequestHandler(IDocumentSession session, IMediator mediator) : IRequestHandler<PaymentCommand, long>
{
    public async Task<long> Handle(PaymentCommand @event, CancellationToken cancellationToken)
    {
        var allPayments = @event.Payments?.ToList() ?? [];
        foreach (var payment in allPayments)
        {
            switch (payment.FailureDate is null || payment.FailureDate == default(DateTime))
            {
                case true:
                    session.Events.Append(@event.OrderId.ToString(), new PaymentApproved
                    {
                        OrderId = @event.OrderId,
                        Payments = [payment]
                    });
                    await session.SaveChangesAsync(cancellationToken); 
                    await mediator.Publish(new PaymentApprovedEvent{ OrderId = @event.OrderId }, cancellationToken);
                    break;
                case false:
                    session.Events.Append(@event.OrderId.ToString(), new PaymentRejected()
                    {
                        OrderId = @event.OrderId,
                        Payments = @event.Payments
                    });
                    await session.SaveChangesAsync(cancellationToken); 
                    await mediator.Publish(new PaymentRejectedEvent{ OrderId = @event.OrderId }, cancellationToken);
                    break;
            }   
        }
        return @event.OrderId;
    }
}