using Accord.Services.Messaging;

namespace Accord.Services.TimedRoles;

public sealed record GrantRequestedDiscordRoleRequest(ulong DiscordUserId, ulong DiscordRoleId)
    : IRequest<ServiceResponse>;
