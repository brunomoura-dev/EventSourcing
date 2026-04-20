using OrderHub.Domain.Model;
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
}
