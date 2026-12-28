using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Accord.Bot.Helpers;
using Accord.Services;
using Remora.Discord.API.Abstractions.Gateway.Events;
using Remora.Discord.API.Abstractions.Objects;
using Remora.Discord.Gateway.Responders;
using Remora.Results;

namespace Accord.Bot.Responders;

public sealed class VoiceChannelLeaseSeedResponder(
    VoiceChannelLeaseOccupancyTracker occupancyTracker,
    DiscordConfiguration discordConfiguration)
    : IResponder<IGuildCreate>, IResponder<IGuildDelete>, IResponder<IReady>
{
    public Task<Result> RespondAsync(IReady gatewayEvent, CancellationToken ct = default)
    {
        occupancyTracker.Invalidate();
        return Task.FromResult(Result.FromSuccess());
    }

    public Task<Result> RespondAsync(IGuildDelete gatewayEvent, CancellationToken ct = default)
    {
        if (gatewayEvent.ID.Value == discordConfiguration.GuildId)
            occupancyTracker.Invalidate();

        return Task.FromResult(Result.FromSuccess());
    }

    public Task<Result> RespondAsync(IGuildCreate gatewayEvent, CancellationToken ct = default)
    {
        if (gatewayEvent.Guild.IsT1 && gatewayEvent.Guild.AsT1.ID.Value == discordConfiguration.GuildId)
            occupancyTracker.Invalidate();
        else if (gatewayEvent.Guild.IsT0 && gatewayEvent.Guild.AsT0.ID.Value == discordConfiguration.GuildId)
            occupancyTracker.Seed(GetOccupants(gatewayEvent.Guild.AsT0.VoiceStates));

        return Task.FromResult(Result.FromSuccess());
    }

    private static IEnumerable<(ulong UserId, ulong ChannelId)> GetOccupants(IEnumerable<IPartialVoiceState> states)
    {
        foreach (var state in states)
        {
            if (!state.UserID.HasValue || !state.ChannelID.HasValue || state.ChannelID.Value is not { } channel)
                continue;

            if (state.Member.HasValue && state.Member.Value.User.HasValue && state.Member.Value.User.Value.IsBot == true)
                continue;

            yield return (state.UserID.Value.Value, channel.Value);
        }
    }
}
