using System;
using System.Threading;
using System.Threading.Tasks;
using Accord.Domain.Model;
using Accord.Services.ChannelFlags;
using Accord.Services.Messaging;
using Accord.Services.Raid;
using Remora.Discord.API.Abstractions.Rest;
using Remora.Discord.API.Objects;
using Remora.Rest.Core;

namespace Accord.Bot.RequestHandlers;

[RegisterTransient]
public class RaidAlertHandler(IDiscordRestChannelAPI channelApi, IDispatcher dispatcher) : IRequestHandler<RaidAlertRequest>
{
    public async Task Handle(RaidAlertRequest request, CancellationToken cancellationToken)
    {
        var channelsToPostTo = await dispatcher.Send(new GetChannelsWithFlagRequest(ChannelFlagType.RaidLogs), cancellationToken);

        var embed = new Embed(Title: "🚨 Raid detected",
            Footer: new EmbedFooter($"{DateTimeOffset.UtcNow:yyyy-MM-dd HH:mm:ss}"));

        foreach (var channel in channelsToPostTo)
        {
            await channelApi.CreateMessageAsync(new Snowflake(channel), embeds: new[] { embed }, ct: cancellationToken);
        }
    }
}