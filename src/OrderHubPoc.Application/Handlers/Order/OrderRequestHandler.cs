using System.Diagnostics;
using Marten;
using OrderHub.Domain.Model.Events;
using OrderHubPoc.Application.Features.Mediator.Contracts;

namespace OrderHubPoc.Application.Handlers.Order;

public class OrderRequestHandler(IDocumentStore store, IMediator mediator)
    : IRequestHandler<OrderCommand, long>
{
    public async Task<long> Handle(OrderCommand @event, CancellationToken cancellationToken)
    {
        await using var session = store.LightweightSession();
        
        session.Events.Append(@event.OrderId.ToString(), @event);
        session.SetHeader("trace-id", Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString());
        session.SetHeader("span-id", Activity.Current?.SpanId.ToString() ?? Guid.NewGuid().ToString());
        await session.SaveChangesAsync(cancellationToken); 
        
        await mediator.Publish(new OrderCreatedEvent { OrderId = @event.OrderId }, cancellationToken);
        return @event.OrderId;
    }
}