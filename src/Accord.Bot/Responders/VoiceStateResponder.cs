using System;
using System.Threading;
using System.Threading.Tasks;
using Accord.Bot.Helpers;
using Accord.Services;
using Accord.Services.Messaging;
using Accord.Services.VoiceSessions;
using Remora.Discord.API.Abstractions.Gateway.Events;
using Remora.Discord.Gateway.Responders;
using Remora.Results;

namespace Accord.Bot.Responders;

public class VoiceStateResponder(CoreEventQueue eventQueue,
    DiscordConfiguration configuration,
    VoiceChannelLeaseOccupancyTracker occupancyTracker) : IResponder<IVoiceStateUpdate>
{
    public async Task<Result> RespondAsync(IVoiceStateUpdate gatewayEvent, CancellationToken ct = new CancellationToken())
    {
        if (!gatewayEvent.GuildID.HasValue || gatewayEvent.GuildID.Value.Value != configuration.GuildId)
            return Result.FromSuccess();

        var hasUser = gatewayEvent.Member.HasValue && gatewayEvent.Member.Value.User.HasValue;
        var isBot = hasUser && gatewayEvent.Member.Value.User.Value.IsBot == true;
        occupancyTracker.ApplyVoiceState(gatewayEvent.UserID.Value, isBot ? null : gatewayEvent.ChannelID?.Value);

        if (!hasUser || isBot)
            return Result.FromSuccess();

        IRequest type = gatewayEvent.ChannelID.HasValue
            ? new StartVoiceSessionRequest(gatewayEvent.GuildID.Value.Value,
                gatewayEvent.UserID.Value,
                gatewayEvent.ChannelID.Value.Value,
                gatewayEvent.SessionID,
                DateTimeOffset.UtcNow)
            : new FinishVoiceSessionRequest(gatewayEvent.GuildID.Value.Value,
                gatewayEvent.UserID.Value,
                gatewayEvent.SessionID,
                DateTimeOffset.UtcNow);

        await eventQueue.Queue(type);

        return Result.FromSuccess();
    }
}
