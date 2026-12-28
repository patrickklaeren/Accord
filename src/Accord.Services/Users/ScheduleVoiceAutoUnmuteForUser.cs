using System;
using System.Threading;
using System.Threading.Tasks;
using Accord.Services.Messaging;

namespace Accord.Services.Users;

public sealed record ScheduleVoiceAutoUnmuteForUserRequest(ulong DiscordUserId) : IRequest<DateTimeOffset?>;

[RegisterTransient]
internal class ScheduleVoiceAutoUnmuteForUserHandler(UserService userService) : IRequestHandler<ScheduleVoiceAutoUnmuteForUserRequest, DateTimeOffset?>
{
    public async Task<DateTimeOffset?> Handle(ScheduleVoiceAutoUnmuteForUserRequest request, CancellationToken cancellationToken)
    {
        return await userService.ScheduleVoiceAutoUnmuteForUser(request.DiscordUserId, cancellationToken);
    }
}