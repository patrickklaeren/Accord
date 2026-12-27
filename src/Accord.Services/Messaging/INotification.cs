using System.Threading;
using System.Threading.Tasks;

namespace Accord.Services.Messaging;

public interface INotification;

public interface INotificationHandler<in TNotification> where TNotification : INotification
{
    Task Handle(TNotification notification, CancellationToken cancellationToken);
}