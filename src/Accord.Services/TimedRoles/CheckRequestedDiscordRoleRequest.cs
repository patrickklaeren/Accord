using Accord.Services.Messaging;

namespace Accord.Services.TimedRoles;

public sealed record CheckRequestedDiscordRoleRequest(ulong DiscordUserId, ulong DiscordRoleId)
    : IRequest<ServiceResponse>;
