using System.Diagnostics;
using OrderHubPoc.Application.Features.Mediator.Contracts;
using OrderHubPoc.Application.Handlers.Order;
using OrderHubPoc.CrossCutting.OpenTelemetry.Metrics;
using Reactive.Kafka;
using Serilog.Context;

namespace OrderHubPoc.EventConsumer.Consumers;

public class OrderConsumer(IMediator mediator, ILogger<OrderConsumer> logger, IMetric metric) 
    : ConsumerBase<OrderCommand>
{
    public override async Task OnConsume(ConsumerMessage<OrderCommand> consumerMessage, ConsumerContext context, CancellationToken cancellationToken)
    {
        Activity.Current?.AddTag("OrderId", consumerMessage.Value.OrderId);
        using var _ = LogContext.PushProperty(nameof(consumerMessage.Value.OrderId), consumerMessage.Value.OrderId);
        
        await mediator.Send(consumerMessage.Value, cancellationToken);
        
        logger.LogInformation("Successfully message consumed");
    }

    public override Task OnConsumeError(ConsumerContext context)
    {
        logger.LogError("Error consuming message from topic {Topic} at partition {Partition} and offset {Offset}", 
            context.ConsumeResult.Topic, context.ConsumeResult.Partition, context.ConsumeResult.Offset);
        
        metric.AddExceptionCount(context.Exception);
        return base.OnConsumeError(context);
    }
}