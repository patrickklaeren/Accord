using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Accord.Domain.Model;
using Accord.Services.Messaging;

namespace Accord.Services.ChannelFlags;

public sealed record GetChannelsWithFlagRequest(ChannelFlagType Flag) : IRequest<List<ulong>>;

[RegisterTransient]
internal class GetChannelsWithFlagHandler(ChannelFlagService channelFlagService)
    : IRequestHandler<GetChannelsWithFlagRequest, List<ulong>>
{
    public async Task<List<ulong>> Handle(GetChannelsWithFlagRequest request, CancellationToken cancellationToken)
    {
        return await channelFlagService.GetChannelIdsWithFlag(request.Flag, cancellationToken);
    }
}