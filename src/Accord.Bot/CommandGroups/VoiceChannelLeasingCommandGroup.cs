using System.ComponentModel;
using System.Threading.Tasks;
using Accord.Bot.Helpers;
using Accord.Services.Messaging;
using Accord.Services.VoiceChannelLeasing;
using Remora.Commands.Attributes;
using Remora.Discord.Commands.Attributes;
using Remora.Discord.Commands.Contexts;
using Remora.Discord.Commands.Feedback.Services;
using Remora.Results;

namespace Accord.Bot.CommandGroups;

[Group("voice")]
public class VoiceChannelLeasingCommandGroup(
    ICommandContext commandContext,
    FeedbackService feedbackService,
    PermissionUserFactory permissionUserFactory,
    IDispatcher dispatcher)
    : AccordCommandGroup
{
    [Command("lease"), Description("Lease a voice channel that is automatically removed once everyone leaves"), Ephemeral]
    public async Task<IResult> LeaseVoiceChannel(
        [MinValue(VoiceChannelLeasingService.MIN_USER_LIMIT)]
        [MaxValue(VoiceChannelLeasingService.MAX_USER_LIMIT)]
        int? maxUsers = null)
    {
        var proxy = commandContext.GetCommandProxy();
        var executingUser = await commandContext.ToPermissionUser(permissionUserFactory);

        var channelName = $"{commandContext.GetExecutingUser().Username}'s channel";

        var response = await dispatcher.Send(new LeaseVoiceChannelRequest(
            executingUser,
            proxy.GuildId.Value,
            channelName,
            maxUsers), CancellationToken);

        await response.GetAction(
            async () => await feedbackService.SendContextualAsync(
                $"Voice channel **{response.Value!.ChannelName}** created. It will be removed automatically once everyone leaves."),
            async () => await feedbackService.SendContextualAsync(response.ErrorMessage));

        return Result.FromSuccess();
    }

    [Command("disband"), Description("Disbands your leased voice channel"), Ephemeral]
    public async Task<IResult> DisbandVoiceChannel()
    {
        var executingUser = await commandContext.ToPermissionUser(permissionUserFactory);

        var response = await dispatcher.Send(new DisbandVoiceChannelRequest(executingUser), CancellationToken);

        await response.GetAction(
            async () => await feedbackService.SendContextualAsync(
                $"Voice channel **{response.Value!.ChannelName}** has been disbanded."),
            async () => await feedbackService.SendContextualAsync(response.ErrorMessage));

        return Result.FromSuccess();
    }
}
