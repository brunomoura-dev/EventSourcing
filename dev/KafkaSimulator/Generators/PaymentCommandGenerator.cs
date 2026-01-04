using Bogus;
using OrderHubPoc.Application.Handlers.Payment;

namespace KafkaSimulator.Generators;

public class PaymentCommandGenerator
{
    public static PaymentCommand Generate(Faker faker)
    {
        return new PaymentCommand
        {
            OrderId = faker.Random.Long(1, 1000),
            Amount = faker.Finance.Amount(10, 1000),
            PaymentMethod = faker.PickRandom<PaymentMethod>()
        };
    }
}