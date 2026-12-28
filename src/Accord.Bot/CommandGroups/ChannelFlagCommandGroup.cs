using System;
using System.ComponentModel;
using System.Threading.Tasks;
using Accord.Bot.Helpers;
using Accord.Bot.Infrastructure;
using Accord.Domain.Model;
using Accord.Services.ChannelFlags;
using Accord.Services.Messaging;
using Remora.Commands.Attributes;
using Remora.Discord.API.Abstractions.Objects;
using Remora.Discord.API.Abstractions.Rest;
using Remora.Discord.Commands.Contexts;
using Remora.Discord.Commands.Feedback.Services;
using Remora.Results;

namespace Accord.Bot.CommandGroups;

[Group("channel-flag")]
public class ChannelFlagCommandGroup(ICommandContext commandContext, 
    IDispatcher dispatcher,
    PermissionUserFactory permissionUserFactory, 
    FeedbackService feedbackService) : AccordCommandGroup
{
    [Command("add"), Description("Add flag to the current channel")]
    public async Task<IResult> AddFlag(ChannelFlagType type, IChannel? channel = null)
    {
        var proxy = commandContext.GetCommandProxy();
        var user = await commandContext.ToPermissionUser(permissionUserFactory);

        var channelId = channel?.ID.Value ?? proxy.ChannelId.Value;

        var response = await dispatcher.Send(new AddChannelFlagRequest(user, type, channelId));

        await response.GetAction(
            async () => await feedbackService.SendContextualAsync($"{type} flag added"),
            async () => await feedbackService.SendContextualAsync(response.ErrorMessage));

        return Result.FromSuccess();
    }

    [Command("remove"), Description("Add flag to the current channel")]
    public async Task<IResult> RemoveFlag(ChannelFlagType type, IChannel? channel = null)
    {
        var user = await commandContext.ToPermissionUser(permissionUserFactory);

        var proxy = commandContext.GetCommandProxy();
        var channelId = channel?.ID.Value ?? proxy.ChannelId.Value;

        var response = await dispatcher.Send(new DeleteChannelFlagRequest(user, type, channelId));

        await response.GetAction(
            async () => await feedbackService.SendContextualAsync($"{type} flag removed"),
            async () => await feedbackService.SendContextualAsync(response.ErrorMessage));

        return Result.FromSuccess();
    }
}
