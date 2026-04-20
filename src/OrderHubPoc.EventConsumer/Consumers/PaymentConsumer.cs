using OrderHubPoc.Application.Features.Mediator.Contracts;
using OrderHubPoc.Application.Handlers.Payment;
using OrderHubPoc.Application.Handlers.Payment.Request;
using Reactive.Kafka;

namespace OrderHubPoc.EventConsumer.Consumers;

public class PaymentConsumer(IMediator mediator) 
    : ConsumerBase<PaymentCommand>
{
    public override async Task OnConsume(ConsumerMessage<PaymentCommand> consumerMessage, ConsumerContext context, CancellationToken cancellationToken)
    {
        await mediator.Send(consumerMessage.Value, cancellationToken);
    }
}