using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;

namespace Accord.Services.Messaging;

// Routes are shared across scopes. Always resolve handlers from the caller's provider.
internal abstract class MessageRoute
{
    public abstract Task Invoke(IServiceProvider services, object message, CancellationToken cancellationToken);
}

internal sealed class RequestRoute<TRequest> : MessageRoute where TRequest : IRequest
{
    public override Task Invoke(IServiceProvider services, object message, CancellationToken cancellationToken) =>
        services.GetRequiredService<IRequestHandler<TRequest>>().Handle((TRequest)message, cancellationToken);
}

internal sealed class RequestRoute<TRequest, TResponse> : MessageRoute where TRequest : IRequest<TResponse>
{
    public override Task<TResponse> Invoke(IServiceProvider services, object message, CancellationToken cancellationToken) =>
        services.GetRequiredService<IRequestHandler<TRequest, TResponse>>().Handle((TRequest)message, cancellationToken);
}

internal sealed class NotificationRoute<TNotification> : MessageRoute where TNotification : INotification
{
    public override async Task Invoke(IServiceProvider services, object message, CancellationToken cancellationToken)
    {
        foreach (var handler in services.GetServices<INotificationHandler<TNotification>>())
            await handler.Handle((TNotification)message, cancellationToken);
    }
}