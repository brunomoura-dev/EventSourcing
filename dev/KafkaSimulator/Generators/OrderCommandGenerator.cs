using Bogus;
using OrderHubPoc.Application.Handlers.Order;

namespace KafkaSimulator.Generators;

public class OrderCommandGenerator
{
    public static OrderCommand Generate(Faker faker)
    {
        return new OrderCommand
        {
            OrderId = faker.Random.Long(100000000, 9999999999),
            CustomerId = faker.Random.Long(10000, 99999),
            OrderDate = faker.Date.Recent(),
            TotalAmount = faker.Finance.Amount(10, 10000),
            ShippingAddress = new ShippingAddress
            {
                Street = faker.Address.StreetAddress(),
                City = faker.Address.City(),
                State = faker.Address.State(),
                ZipCode = faker.Address.ZipCode(),
                Country = faker.Address.Country()
            }
        };
    }
}