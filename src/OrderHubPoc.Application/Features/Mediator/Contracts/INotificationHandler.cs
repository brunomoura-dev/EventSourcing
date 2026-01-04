using OrderHub.Domain.Contracts;

namespace OrderHubPoc.Application.Features.Mediator.Contracts
{

    public interface INotificationHandler<in TNotification>
        where TNotification : INotification
    {
        Task Handle(TNotification notification, CancellationToken cancellationToken);
    }
}