using Accord.Services.Messaging;

namespace Accord.Services.Users;

public sealed record VoiceUnmuteUserInDiscordRequest(ulong DiscordUserId) : INotification;
