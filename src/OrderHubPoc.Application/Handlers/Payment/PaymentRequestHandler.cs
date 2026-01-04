using OrderHubPoc.Application.Features.Mediator.Contracts;

namespace OrderHubPoc.Application.Handlers.Payment;

public class PaymentRequestHandler : IRequestHandler<PaymentCommand, ValidationResult<long>>
{
    public async Task<ValidationResult<long>> Handle(PaymentCommand request, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }
}