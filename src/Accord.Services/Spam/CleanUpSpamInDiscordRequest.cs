using System.Collections.Generic;
using Accord.Services.Messaging;

namespace Accord.Services.Spam;

public sealed record CleanUpSpamInDiscordRequest(
    ulong DiscordUserId,
    IReadOnlyCollection<SpamMatch> Messages,
    int TimeoutInSeconds
) : INotification;
