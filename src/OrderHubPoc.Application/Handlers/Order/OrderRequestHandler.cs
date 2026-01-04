using Marten;
using OrderHub.Domain.Model.Events;
using OrderHubPoc.Application.Features.Mediator.Contracts;

namespace OrderHubPoc.Application.Handlers.Order;

public class OrderRequestHandler(IDocumentSession session, IMediator mediator)
    : IRequestHandler<OrderCommand, long>
{
    public async Task<long> Handle(OrderCommand request, CancellationToken cancellationToken)
    {
        session.Events.Append(request.OrderId.ToString(), request);
        await session.SaveChangesAsync(cancellationToken);
        
        await mediator.Publish(new OrderCreatedEvent { OrderId = request.OrderId }, cancellationToken);
        
        return request.OrderId;
    }
}