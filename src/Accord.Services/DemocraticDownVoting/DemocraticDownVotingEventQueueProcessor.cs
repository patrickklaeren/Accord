using System;
using System.Threading;
using System.Threading.Tasks;
using Accord.Services.Messaging;
using Accord.Services.Users;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Accord.Services.DemocraticDownVoting;

public class DemocraticDownVotingEventQueueProcessor(ILogger<DemocraticDownVotingEventQueueProcessor> logger, 
    IServiceScopeFactory serviceScopeFactory, 
    DemocraticDownVotingEventQueue eventQueue) 
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var queuedItem =
                await eventQueue.Dequeue(stoppingToken);

            try
            {
                using var scope = serviceScopeFactory.CreateScope();
                var services = scope.ServiceProvider;

                var dispatcher = services.GetRequiredService<IDispatcher>();

                if (queuedItem is IEnsureUserExistsRequest userEvent)
                {
                    await dispatcher.Send(new EnsureUserExistsRequest(userEvent.DiscordUserId), stoppingToken);
                }

                await dispatcher.Send(queuedItem, stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex,
                    "Error occurred executing {queuedItem}", nameof(queuedItem));
            }
        }
    }

    public override async Task StopAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Starboard event queue processor is stopping.");
        await base.StopAsync(stoppingToken);
    }
}