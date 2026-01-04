using Marten.Events.Aggregation;

namespace OrderHubPoc.Application.Handlers.Order;

public class OrderProjection : SingleStreamProjection<long, OrderHub.Domain.Model.Order>
{
    // public async Task ApplyAsync(IDocumentOperations operations, IReadOnlyList<IEvent> events, CancellationToken cancellation)
    // {
    //     foreach (var @event in events)
    //     {
    //         if (@event.Data is OrderCreatedCommand orderCreated)
    //         {
    //             // Here you can implement the logic to update read models or perform other actions
    //             // based on the OrderCreatedCommand event.
    //             // For example, you might want to create a new OrderReadModel and store it in the database.
    //         }
    //     }
    // }
}