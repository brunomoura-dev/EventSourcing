using Bogus;
using OrderHubPoc.Application.Handlers.Payment.Request;

namespace KafkaSimulator.Generators;

public class PaymentCommandGenerator
{
    public static PaymentCommand Generate(Faker faker)
    {
        var paymentCount = faker.Random.Int(1, 3);
        
        return new PaymentCommand
        {
            OrderId = faker.Random.Long(999999900, 999999999),
            Payments = Enumerable.Range(1, paymentCount)
                .Select(_ => new Payment
                {
                    Id = faker.Random.Long(1000, 999999),
                    PaymentDate = faker.Date.Recent(30),
                    Amount = faker.Finance.Amount(50, 1000),
                    FailureDate = faker.Random.Bool(0.2f) ? faker.Date.Recent(5) : default,
                    Reason = faker.Random.Bool(0.2f) ? faker.Lorem.Sentence(5) : string.Empty,
                    Installments = faker.Random.Decimal(1, 12),
                    PaymentTypeId = faker.Random.Int(1, 5),
                    PaymentType = faker.PickRandom("CreditCard", "DebitCard", "Cash", "BankTransfer", "Pix"),
                    PaymentStatus = faker.PickRandom("Pending", "Approved", "Rejected", "Cancelled")
                })
                .ToList()
        };
    }
}