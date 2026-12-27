using System.Threading;
using System.Threading.Tasks;

namespace Accord.Services.Messaging;

public interface IRequest;

public interface IRequest<TResponse>;

public interface IRequestHandler<in TRequest> where TRequest : IRequest
{
    Task Handle(TRequest request, CancellationToken cancellationToken);
}

public interface IRequestHandler<in TRequest, TResponse> where TRequest : IRequest<TResponse>
{
    Task<TResponse> Handle(TRequest request, CancellationToken cancellationToken);
}