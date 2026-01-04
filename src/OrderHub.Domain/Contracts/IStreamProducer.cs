namespace OrderHub.Domain.Contracts;

public interface IStreamProducer
{
    Task<bool> SendAsync<T>(string streamName, T @event, CancellationToken cancellationToken = default)
        where T : INotification;
}