using Accord.Services.Messaging;

namespace Accord.Services.VoiceChannelLeasing;

public sealed record DeleteLeasedVoiceChannelRequest(ulong DiscordChannelId, bool OnlyIfEmpty) : IRequest<ServiceResponse>;
