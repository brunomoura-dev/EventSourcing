using Microsoft.Extensions.DependencyInjection;
using OrderHub.Domain.Contracts;
using OrderHubPoc.Application.Features.Mediator.Contracts;
using IMediator = OrderHubPoc.Application.Features.Mediator.Contracts.IMediator;
using INotification = OrderHub.Domain.Contracts.INotification;

namespace OrderHubPoc.Application.Features.Mediator
{
    using IMediator = IMediator;

    public class Mediator(IServiceScopeFactory serviceScopeFactory) : IMediator
    {
        public async Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
        {
            using var scope = serviceScopeFactory.CreateScope();
            
            var handlerType = typeof(IRequestHandler<,>).MakeGenericType(request.GetType(), typeof(TResponse));
            var handler = scope.ServiceProvider.GetRequiredService(handlerType);

            return await (Task<TResponse>)handlerType
                .GetMethod("Handle")!
                .Invoke(handler, [request, cancellationToken])!;
        }

        public async Task Publish<TNotification>(TNotification notification, CancellationToken cancellationToken = default)
            where TNotification : INotification
        {
            using var scope = serviceScopeFactory.CreateScope();
            
            var handlerType = typeof(INotificationHandler<>).MakeGenericType(notification.GetType());
            var handler = scope.ServiceProvider.GetService(handlerType)
                          ?? throw new InvalidOperationException($"Handler not found for {notification.GetType().Name}");
            
            await (Task)handlerType
                .GetMethod("Handle")!
                .Invoke(handler, [notification, cancellationToken])!;
        }
    }
}