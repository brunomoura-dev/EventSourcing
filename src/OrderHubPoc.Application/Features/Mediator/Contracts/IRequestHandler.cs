using OrderHub.Domain.Contracts;

namespace OrderHubPoc.Application.Features.Mediator.Contracts
{

    public interface IRequestHandler<in TRequest, TResponse>
        where TRequest : IRequest<TResponse>
    {
        Task<TResponse> Handle(TRequest request, CancellationToken cancellationToken);
    }
}