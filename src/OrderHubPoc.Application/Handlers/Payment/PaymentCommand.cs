using OrderHub.Domain.Contracts;
using OrderHubPoc.Application.Features.Mediator.Contracts;

namespace OrderHubPoc.Application.Handlers.Payment;

public record PaymentCommand : IRequest<ValidationResult<long>>
{
    public long OrderId { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethod? PaymentMethod { get; set; }
}

public record PaymentMethod
{
    public string MethodType { get; set; } = null!;
    public string Details { get; set; } = null!;
}