using MongoDB.Bson.Serialization.Attributes;
using Via.MongoDb.DbContext;

namespace OrderHub.Domain.Model;

public class Order(long orderId, bool isNew = false) : Entity
{
    public long OrderId { get; init; } = orderId;
    [BsonIgnore] public bool IsNew { get; } = isNew;
    public long CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public ShippingAddress? ShippingAddress { get; set; }
    public ICollection<Payments> Payments { get; set; } = new List<Payments>();
    public Metada Metadata { get; set; } = new();
}

public class Payments
{
    public long Id { get; set; }
    public decimal AmountPaid { get; set; }
    public DateTime PaymentDate { get; set; }
}

public record ShippingAddress
{
    public string Street { get; set; } = null!;
    public string City { get; set; } = null!;
    public string State { get; set; } = null!;
    public string ZipCode { get; set; } = null!;
    public string Country { get; set; } = null!;
}
