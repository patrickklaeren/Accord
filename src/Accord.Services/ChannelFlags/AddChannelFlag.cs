using System.Linq;
using Accord.Domain.Model;
using System.Threading;
using System.Threading.Tasks;
using Accord.Services.Messaging;
using Accord.Services.Permissions;
using Microsoft.EntityFrameworkCore;

namespace Accord.Services.ChannelFlags;

public sealed record AddChannelFlagRequest(PermissionUser User, ChannelFlagType Flag, ulong DiscordChannelId) 
    : IRequest<ServiceResponse>;

[RegisterTransient]
internal class AddChannelFlagHandler(UserPermissionService userPermissionService, 
    ChannelFlagService channelFlagService) : IRequestHandler<AddChannelFlagRequest, ServiceResponse>
{
    public async Task<ServiceResponse> Handle(AddChannelFlagRequest request, CancellationToken cancellationToken)
    {
        var hasPermission = await userPermissionService.HasPermission(request.User, PermissionType.ManageFlags);

        if (!hasPermission)
        {
            return ServiceResponse.Fail("Missing permission");
        }
        
        return await channelFlagService.AddChannelFlag(request.DiscordChannelId, request.Flag, cancellationToken);
    }
}