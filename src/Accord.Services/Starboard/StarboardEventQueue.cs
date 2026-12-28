using System.Threading;
using System.Threading.Tasks;
using Accord.Services.Messaging;

namespace Accord.Services.Starboard;

[RegisterSingleton(typeof(StarboardEventQueue))]
public class StarboardEventQueue
{
    private readonly EventQueue _queue = new();
    public ValueTask Queue(IRequest queuedEvent) => _queue.Queue(queuedEvent);
    public ValueTask<IRequest> Dequeue(CancellationToken cancellationToken) => _queue.Dequeue(cancellationToken);
}