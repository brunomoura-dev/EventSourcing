using Marten;

namespace OrderHubPoc.Application.Handlers.Order;

public class OrderQueryHandler(IDocumentSession session)
{
    public async Task<OrderHub.Domain.Model.Order?> GetOrderByIdAsync(long orderId, CancellationToken cancellationToken = default)
    {
        return await session.LoadAsync<OrderHub.Domain.Model.Order>(orderId, cancellationToken);
    }
    
    public async Task<IReadOnlyList<OrderHub.Domain.Model.Order>> GetAllOrdersAsync(CancellationToken cancellationToken = default)
    {
        return await session.Query<OrderHub.Domain.Model.Order>()
            .ToListAsync(cancellationToken);
    }
    
    public async Task<IReadOnlyList<OrderHub.Domain.Model.Order>> GetOrdersByCustomerAsync(long customerId, CancellationToken cancellationToken = default)
    {
        return await session.Query<OrderHub.Domain.Model.Order>()
            .Where(o => o.CustomerId == customerId)
            .ToListAsync(cancellationToken);
    }
    
    public async Task<IReadOnlyList<OrderHub.Domain.Model.Order>> GetOrdersByDateRangeAsync(
        DateTime startDate, 
        DateTime endDate, 
        CancellationToken cancellationToken = default)
    {
        return await session.Query<OrderHub.Domain.Model.Order>()
            .Where(o => o.CreatedAt >= startDate && o.CreatedAt <= endDate)
            .ToListAsync(cancellationToken);
    }
    
    public async Task<IReadOnlyList<OrderHub.Domain.Model.Order>> GetOrdersByMinAmountAsync(
        decimal minAmount, 
        CancellationToken cancellationToken = default)
    {
        return await session.Query<OrderHub.Domain.Model.Order>()
            .Where(o => o.TotalAmount >= minAmount)
            .OrderByDescending(o => o.TotalAmount)
            .ToListAsync(cancellationToken);
    }
    
    public async Task<List<OrderCommand>> GetOrderEventHistoryAsync(long orderId, CancellationToken cancellationToken = default)
    {
        var events = await session.Events.FetchStreamAsync(orderId.ToString(), token: cancellationToken);
        return events.Select(e => e.Data).OfType<OrderCommand>().ToList();
    }
    
    public async Task<(OrderHub.Domain.Model.Order? Order, List<OrderCommand> Events)> GetOrderWithHistoryAsync(
        long orderId, 
        CancellationToken cancellationToken = default)
    {
        var order = await GetOrderByIdAsync(orderId, cancellationToken);
        var events = await GetOrderEventHistoryAsync(orderId, cancellationToken);
        
        return (order, events);
    }
}

