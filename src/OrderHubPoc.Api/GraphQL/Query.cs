using OrderHub.Domain.Model;
using OrderHubPoc.Application.Handlers.Order;
using Via.MongoDb.DbContext.Interfaces;

namespace OrderHubPoc.Api.GraphQL;

/// <summary>
/// GraphQL Query root for Order Hub API
/// </summary>
public class Query
{
    /// <summary>
    /// Get all orders from MongoDB with pagination
    /// </summary>
    [UseOffsetPaging(IncludeTotalCount = true)]
    [UseFiltering]
    [UseSorting]
    public async Task<IEnumerable<Order>> GetOrders([Service] IRepository<Order> repository, CancellationToken cancellationToken)
    {
        var orders = await repository.FindAsync(_ => true, cancellationToken: cancellationToken);
        return orders;
    }

    /// <summary>
    /// Get a specific order by OrderId from MongoDB
    /// </summary>
    public async Task<Order?> GetOrderById(long orderId, [Service] IRepository<Order> repository, CancellationToken cancellationToken)
    {
        return await repository.FindOneAsync(o => o.OrderId == orderId, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Get orders by CustomerId from MongoDB with pagination
    /// </summary>
    [UseOffsetPaging(IncludeTotalCount = true)]
    [UseFiltering]
    [UseSorting]
    public async Task<IEnumerable<Order>> GetOrdersByCustomer(long customerId, [Service] IRepository<Order> repository, CancellationToken cancellationToken)
    {
        var orders = await repository.FindAsync(o => o.CustomerId == customerId, cancellationToken: cancellationToken);
        return orders;
    }

    /// <summary>
    /// Get orders by customer name (partial match) from MongoDB with pagination
    /// </summary>
    [UseOffsetPaging(IncludeTotalCount = true)]
    [UseFiltering]
    [UseSorting]
    public async Task<IEnumerable<Order>> GetOrdersByCustomerName(string customerName, [Service] IRepository<Order> repository, CancellationToken cancellationToken)
    {
        var orders = await repository.FindAsync(o => o.CustomerName.Contains(customerName), cancellationToken: cancellationToken);
        return orders;
    }

    /// <summary>
    /// Get orders with total amount greater than specified value with pagination
    /// </summary>
    [UseOffsetPaging(IncludeTotalCount = true)]
    [UseFiltering]
    [UseSorting]
    public async Task<IEnumerable<Order>> GetOrdersByMinAmount(decimal minAmount, [Service] IRepository<Order> repository, CancellationToken cancellationToken)
    {
        var orders = await repository.FindAsync(o => o.TotalAmount >= minAmount, cancellationToken: cancellationToken);
        return orders;
    }

    /// <summary>
    /// Get orders by city with pagination
    /// </summary>
    [UseOffsetPaging(IncludeTotalCount = true)]
    [UseFiltering]
    [UseSorting]
    public async Task<IEnumerable<Order>> GetOrdersByCity(string city, [Service] IRepository<Order> repository, CancellationToken cancellationToken)
    {
        var orders = await repository.FindAsync(o => o.ShippingAddress != null && 
                                                      o.ShippingAddress.City == city, 
                                                 cancellationToken: cancellationToken);
        return orders;
    }

    // ==================== EVENT SOURCING SNAPSHOT QUERIES ====================

    /// <summary>
    /// Get an Order snapshot at a specific version (Event Sourcing)
    /// </summary>
    /// <param name="orderId">The order ID</param>
    /// <param name="version">The version number to retrieve (1-based)</param>
    /// <param name="snapshotService">Snapshot service</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Order snapshot at the specified version</returns>
    public async Task<OrderSnapshot?> GetOrderSnapshotByVersion(
        long orderId, 
        int version, 
        [Service] OrderSnapshotService snapshotService, 
        CancellationToken cancellationToken)
    {
        return await snapshotService.GetSnapshotAtVersionAsync(orderId, version, cancellationToken);
    }

    /// <summary>
    /// Get an Order snapshot at a specific point in time (Event Sourcing)
    /// </summary>
    /// <param name="orderId">The order ID</param>
    /// <param name="timestamp">The timestamp to retrieve the state at</param>
    /// <param name="snapshotService">Snapshot service</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Order snapshot at the specified timestamp</returns>
    public async Task<OrderSnapshot?> GetOrderSnapshotByTimestamp(
        long orderId, 
        DateTimeOffset timestamp, 
        [Service] OrderSnapshotService snapshotService, 
        CancellationToken cancellationToken)
    {
        return await snapshotService.GetSnapshotAtTimestampAsync(orderId, timestamp, cancellationToken);
    }

    /// <summary>
    /// Get all snapshots (complete version history) for an Order (Event Sourcing)
    /// </summary>
    /// <param name="orderId">The order ID</param>
    /// <param name="snapshotService">Snapshot service</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of all Order snapshots from version 1 to current</returns>
    public async Task<List<OrderSnapshot>> GetOrderSnapshotHistory(
        long orderId, 
        [Service] OrderSnapshotService snapshotService, 
        CancellationToken cancellationToken)
    {
        return await snapshotService.GetAllSnapshotsAsync(orderId, cancellationToken);
    }

    /// <summary>
    /// Get the raw event history for an Order (Event Sourcing)
    /// </summary>
    /// <param name="orderId">The order ID</param>
    /// <param name="snapshotService">Snapshot service</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of all events that affected this Order</returns>
    public async Task<List<OrderEvent>> GetOrderEventHistory(
        long orderId, 
        [Service] OrderSnapshotService snapshotService, 
        CancellationToken cancellationToken)
    {
        return await snapshotService.GetEventHistoryAsync(orderId, cancellationToken);
    }
}
