using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Accord.Bot.Helpers;
using Accord.Domain.Model;
using Accord.Services.ChannelFlags;
using Accord.Services.Helpers;
using Accord.Services.Messaging;
using Accord.Services.VoiceSessions;
using Humanizer;
using Remora.Discord.API.Abstractions.Rest;
using Remora.Discord.API.Objects;
using Remora.Rest.Core;

namespace Accord.Bot.RequestHandlers;

[RegisterTransient]
public class LeftVoiceHandler(IDiscordRestChannelAPI channelApi, 
    IDiscordRestGuildAPI guildApi, 
    IDispatcher dispatcher,
    ThumbnailHelper thumbnailHelper) 
    : INotificationHandler<LeftVoiceRequest>
{
    public async Task Handle(LeftVoiceRequest request, CancellationToken cancellationToken)
    {
        var channels = await dispatcher.Send(new GetChannelsWithFlagRequest(ChannelFlagType.VoiceLogs), cancellationToken);

        if (!channels.Any())
            return;

        var guildMember = await guildApi.GetGuildMemberAsync(new Snowflake(request.DiscordGuildId), new Snowflake(request.DiscordUserId), cancellationToken);

        if (!guildMember.IsSuccess || !guildMember.Entity.User.HasValue)
            return;

        var user = guildMember.Entity.User.Value!;

        var avatar = thumbnailHelper.GetAvatar(user);

        var span = (request.DisconnectedDateTime - request.ConnectedDateTime).Humanize();

        var embed = new Embed(Title: $"📢 {user.Username} left voice",
            Description: $"{user.ID.ToUserMention()} ({user.ID.Value}) left {DiscordFormatter.ChannelIdToMention(request.DiscordChannelId)} after {span}",
            Footer: new EmbedFooter($"Session ID: {request.DiscordSessionId}"),
            Thumbnail: avatar);

        foreach (var channel in channels)
        {
            await channelApi.CreateMessageAsync(new Snowflake(channel), embeds: new[] { embed }, ct: cancellationToken);
        }
    }
}