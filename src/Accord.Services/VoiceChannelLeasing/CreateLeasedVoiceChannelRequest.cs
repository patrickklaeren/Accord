using Accord.Services.Messaging;

namespace Accord.Services.VoiceChannelLeasing;

public sealed record CreateLeasedVoiceChannelRequest(
    ulong DiscordGuildId,
    ulong OwnerUserId,
    string ChannelName,
    int? MaxUsers) : IRequest<ServiceResponse<CreatedVoiceChannelDto>>;

public sealed record CreatedVoiceChannelDto(ulong ChannelId, ulong? ParentCategoryId);
