using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Accord.Domain.Model;
using Accord.Services;
using Accord.Services.ChannelFlags;
using Accord.Services.Messaging;
using Accord.Services.VoiceChannelLeasing;
using Remora.Discord.API.Abstractions.Objects;
using Remora.Discord.API.Abstractions.Rest;
using Remora.Discord.API.Objects;
using Remora.Rest.Core;

namespace Accord.Bot.RequestHandlers;

[RegisterTransient]
public class CreateLeasedVoiceChannelHandler(
    IDiscordRestGuildAPI guildApi,
    IDiscordRestChannelAPI channelApi,
    DiscordConfiguration configuration,
    IDispatcher dispatcher)
    : IRequestHandler<CreateLeasedVoiceChannelRequest, ServiceResponse<CreatedVoiceChannelDto>>
{
    private static readonly DiscordPermissionSet OwnerPermissions = new(
        DiscordPermission.MuteMembers,
        DiscordPermission.DeafenMembers,
        DiscordPermission.MoveMembers);

    public async Task<ServiceResponse<CreatedVoiceChannelDto>> Handle(
        CreateLeasedVoiceChannelRequest request,
        CancellationToken cancellationToken)
    {
        if (request.DiscordGuildId != configuration.GuildId)
            return ServiceResponse.Fail<CreatedVoiceChannelDto>("Voice leasing is unavailable in this server.");

        var leaseCategoryIds = await dispatcher.Send(
            new GetChannelsWithFlagRequest(ChannelFlagType.VoiceLeaseCategory),
            cancellationToken);

        if (leaseCategoryIds.Count > 1)
            return ServiceResponse.Fail<CreatedVoiceChannelDto>("Only one voice lease category may be configured.");

        Optional<Snowflake?> parentId = default;
        IReadOnlyList<IPermissionOverwrite> categoryOverwrites = [];
        if (leaseCategoryIds is [var categoryId])
        {
            var category = await channelApi.GetChannelAsync(new Snowflake(categoryId), cancellationToken);
            if (!category.IsSuccess)
                return ServiceResponse.Fail<CreatedVoiceChannelDto>("Could not verify the voice lease category. Check the channel and bot permissions.");

            if (category.Entity.Type != ChannelType.GuildCategory
                || !category.Entity.GuildID.HasValue || category.Entity.GuildID.Value.Value != request.DiscordGuildId)
                return ServiceResponse.Fail<CreatedVoiceChannelDto>("The voice lease category must be a category in this server.");

            if (!category.Entity.PermissionOverwrites.HasValue)
                return ServiceResponse.Fail<CreatedVoiceChannelDto>("Could not read the voice lease category permissions.");

            parentId = category.Entity.ID;
            categoryOverwrites = category.Entity.PermissionOverwrites.Value;
        }

        var userLimit = request.MaxUsers.HasValue
            ? new Optional<int?>(request.MaxUsers.Value)
            : default;

        var result = await guildApi.CreateGuildVoiceChannelAsync(
            new Snowflake(request.DiscordGuildId),
            request.ChannelName,
            userLimit: userLimit,
            permissionOverwrites: new(GetPermissionOverwrites(request.OwnerUserId, categoryOverwrites)),
            parentID: parentId,
            reason: "Leased voice channel",
            ct: cancellationToken);

        if (!result.IsSuccess)
        {
            return ServiceResponse.Fail<CreatedVoiceChannelDto>("Failed to create the voice channel");
        }

        var channel = result.Entity;
        var parentCategoryId = channel.ParentID.HasValue ? channel.ParentID.Value?.Value : null;
        return ServiceResponse.Ok(new CreatedVoiceChannelDto(channel.ID.Value, parentCategoryId));
    }

    private static IReadOnlyList<IPartialPermissionOverwrite> GetPermissionOverwrites(
        ulong ownerUserId,
        IReadOnlyList<IPermissionOverwrite> categoryOverwrites)
    {
        // Explicit channel overwrites replace category syncing, so carry over the category's access rules.
        var overwrites = new List<IPartialPermissionOverwrite>(categoryOverwrites.Count + 1);
        var allow = OwnerPermissions.Value;
        var deny = DiscordPermissionSet.Empty.Value;
        foreach (var overwrite in categoryOverwrites)
        {
            if (overwrite.Type == PermissionOverwriteType.Member && overwrite.ID.Value == ownerUserId)
            {
                allow |= overwrite.Allow.Value;
                deny = overwrite.Deny.Value & ~OwnerPermissions.Value;
            }
            else
            {
                overwrites.Add(overwrite);
            }
        }

        overwrites.Add(new PermissionOverwrite(
            new Snowflake(ownerUserId),
            PermissionOverwriteType.Member,
            Allow: new DiscordPermissionSet(allow),
            Deny: new DiscordPermissionSet(deny)));
        return overwrites;
    }
}
