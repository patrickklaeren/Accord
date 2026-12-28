using System;
using System.Threading;
using System.Threading.Tasks;
using Accord.Bot.Helpers;
using Accord.Services.Messaging;
using Accord.Services.VoiceChannelLeasing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Accord.Bot.HostedServices;

public sealed class VoiceChannelLeaseCleanupHostedService(
    IServiceScopeFactory serviceScopeFactory,
    VoiceChannelLeaseOccupancyTracker occupancyTracker,
    ILogger<VoiceChannelLeaseCleanupHostedService> logger) : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan CreationGracePeriod = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (occupancyTracker.IsReady)
                    await CleanUpEmptyLeases(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Failed to check voice channel leases");
            }

            await Task.Delay(PollInterval, stoppingToken);
        }
    }

    private async Task CleanUpEmptyLeases(CancellationToken stoppingToken)
    {
        using var scope = serviceScopeFactory.CreateScope();
        var dispatcher = scope.ServiceProvider.GetRequiredService<IDispatcher>();
        var leases = await dispatcher.Send(new GetActiveVoiceChannelLeasesRequest(), stoppingToken);

        foreach (var lease in leases)
        {
            stoppingToken.ThrowIfCancellationRequested();
            var withinGrace = DateTimeOffset.UtcNow - lease.CreatedDateTime < CreationGracePeriod;
            if (!occupancyTracker.CanDelete(lease.DiscordChannelId, requirePreviousOccupant: withinGrace))
                continue;

            try
            {
                using var leaseScope = serviceScopeFactory.CreateScope();
                var result = await leaseScope.ServiceProvider.GetRequiredService<IDispatcher>()
                    .Send(new CloseVoiceChannelLeaseRequest(lease.Id), stoppingToken);
                if (result.Failure)
                    logger.LogWarning("Could not close voice lease {LeaseId}: {Reason}", lease.Id, result.ErrorMessage);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Failed to close voice lease {LeaseId}", lease.Id);
            }
        }
    }
}
