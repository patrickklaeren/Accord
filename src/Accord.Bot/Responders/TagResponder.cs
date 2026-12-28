using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Accord.Bot.Helpers;
using Accord.Services.Messaging;
using Accord.Services.UserBotMessages;
using Remora.Discord.API.Abstractions.Gateway.Events;
using Remora.Discord.API.Abstractions.Objects;
using Remora.Discord.API.Abstractions.Rest;
using Remora.Discord.API.Objects;
using Remora.Discord.Gateway.Responders;
using Remora.Results;

namespace Accord.Bot.Responders;

public class TagResponder(TagHelper tagHelper, IDiscordRestChannelAPI channelApi, IDispatcher dispatcher) : IResponder<IMessageCreate>
{
    public async Task<Result> RespondAsync(IMessageCreate gatewayEvent, CancellationToken ct = new CancellationToken())
    {
        if (gatewayEvent.Author.IsBot.HasValue || gatewayEvent.Author.IsSystem.HasValue)
            return Result.FromSuccess();

        var tags = await tagHelper.TryGetTags(gatewayEvent.Content);

        foreach (var tag in tags)
        {
            var reply = await channelApi.CreateMessageAsync(gatewayEvent.ChannelID,
                tag,
                messageReference: gatewayEvent.MessageReference,
                allowedMentions: new AllowedMentions(Parse: new List<MentionType>()),
                ct: ct);

            if (reply.IsSuccess)
            {
                await dispatcher.Publish(new AddUserBotMessageRequest(reply.Entity.ID.Value, reply.Entity.ChannelID.Value, gatewayEvent.Author.ID.Value), ct);
            }
        }

        return Result.FromSuccess();
    }
}