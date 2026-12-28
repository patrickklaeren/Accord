using System;
using System.Collections.Frozen;
using System.Threading;
using System.Threading.Tasks;

namespace Accord.Services.Messaging;

[RegisterScoped]
internal sealed class Dispatcher(IServiceProvider services, FrozenDictionary<Type, MessageRoute> routes) : IDispatcher
{
    public Task Send(IRequest request, CancellationToken cancellationToken = default) =>
        Dispatch(request, cancellationToken);

    public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default) =>
        (Task<TResponse>)Dispatch(request, cancellationToken);

    public Task Publish(INotification notification, CancellationToken cancellationToken = default) =>
        Dispatch(notification, cancellationToken);

    private Task Dispatch(object message, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);
        if (!routes.TryGetValue(message.GetType(), out var route))
            throw new InvalidOperationException($"No route registered for {message.GetType()}.");

        return route.Invoke(services, message, cancellationToken);
    }
}