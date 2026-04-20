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
        var command = consumerMessage.Value;
        
        Activity.Current?.AddTag("OrderId", command.OrderId);
        using var _ = LogContext.PushProperty(nameof(command.OrderId), command.OrderId);
        
        await mediator.Send(command, cancellationToken);
        
        logger.LogInformation("Successfully message consumed");
    }

    public override Task OnConsumeError(ConsumerContext context)
    {
        if(context.ConsumeResult is not null)
            logger.LogError("Error consuming message from topic {Topic} at partition {Partition} and offset {Offset}", 
                context.ConsumeResult.Topic, context.ConsumeResult.Partition, context.ConsumeResult.Offset);
        else
            logger.LogError("Error consuming message: {Error}", context.Exception.Message);
        
        metric.AddExceptionCount(context.Exception);
        return base.OnConsumeError(context);
    }
}