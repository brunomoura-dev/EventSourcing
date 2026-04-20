using OrderHub.Domain.Contracts;

namespace OrderHubPoc.Application.Handlers.Order;

public record OrderCommand : IRequest<long>
{
    public long OrderId { get; init; }
    public long CustomerId { get; set; }
    public DateTime OrderDate { get; set; }
    public decimal TotalAmount { get; set; }
    public ShippingAddress? ShippingAddress { get; set; }
    public string CustomerName { get; set; } = string.Empty;
}

public record ShippingAddress
{
    public string Street { get; set; } = null!;
    public string City { get; set; } = null!;
    public string State { get; set; } = null!;
    public string ZipCode { get; set; } = null!;
    public string Country { get; set; } = null!;
}