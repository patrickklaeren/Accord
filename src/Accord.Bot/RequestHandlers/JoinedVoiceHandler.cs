using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Accord.Bot.Helpers;
using Accord.Domain.Model;
using Accord.Services.ChannelFlags;
using Accord.Services.Helpers;
using Accord.Services.Messaging;
using Accord.Services.VoiceSessions;
using Remora.Discord.API.Abstractions.Rest;
using Remora.Discord.API.Objects;
using Remora.Rest.Core;

namespace Accord.Bot.RequestHandlers;

[RegisterTransient]
public class JoinedVoiceHandler(IDiscordRestChannelAPI channelApi, 
    IDiscordRestGuildAPI guildApi, 
    IDispatcher dispatcher,
    ThumbnailHelper thumbnailHelper) 
    : INotificationHandler<JoinedVoiceRequest>
{
    public async Task Handle(JoinedVoiceRequest request, CancellationToken cancellationToken)
    {
        var channels = await dispatcher.Send(new GetChannelsWithFlagRequest(ChannelFlagType.VoiceLogs), cancellationToken);

        if (!channels.Any())
            return;

        var guildMember = await guildApi.GetGuildMemberAsync(new Snowflake(request.DiscordGuildId), new Snowflake(request.DiscordUserId), cancellationToken);

        if (!guildMember.IsSuccess || !guildMember.Entity.User.HasValue)
            return;

        var user = guildMember.Entity.User.Value!;

        var avatar = thumbnailHelper.GetAvatar(user);

        var embed = new Embed(Title: $"📢 {user.Username} joined voice",
            Description: $"{user.ID.ToUserMention()} ({user.ID.Value}) joined {DiscordFormatter.ChannelIdToMention(request.DiscordChannelId)}",
            Footer: new EmbedFooter($"Session ID: {request.DiscordSessionId}"),
            Thumbnail: avatar);

        foreach (var channel in channels)
        {
            await channelApi.CreateMessageAsync(new Snowflake(channel), embeds: new[] { embed }, ct: cancellationToken);
        }
    }
}