using OrderHub.Domain.Model;

namespace OrderHubPoc.Api.GraphQL.Types;

/// <summary>
/// GraphQL Type for Order
/// </summary>
public class OrderType : ObjectType<Order>
{
    protected override void Configure(IObjectTypeDescriptor<Order> descriptor)
    {
        descriptor.Description("Represents an aggregated order from MongoDB");

        descriptor
            .Field(o => o.OrderId)
            .Description("The unique identifier of the order");

        descriptor
            .Field(o => o.CustomerId)
            .Description("The customer identifier who placed the order");

        descriptor
            .Field(o => o.CustomerName)
            .Description("The name of the customer");

        descriptor
            .Field(o => o.TotalAmount)
            .Description("The total amount of the order");

        descriptor
            .Field(o => o.ShippingAddress)
            .Description("The shipping address for the order");

        descriptor
            .Field(o => o.Payments)
            .Description("List of payments associated with this order");

        descriptor
            .Field(o => o.Metadata)
            .Description("Event sourcing metadata");

        descriptor
            .Field(o => o.CreatedAt)
            .Description("When the order was created");

        descriptor
            .Field(o => o.UpdatedAt)
            .Description("When the order was last updated");

        // Ignore internal fields
        descriptor
            .Ignore(o => o.IsNew);
    }
}
