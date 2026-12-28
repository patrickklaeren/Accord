using System.Threading;
using System.Threading.Tasks;
using Accord.Bot.Helpers;
using Accord.Services;
using Accord.Services.Messaging;
using Accord.Services.VoiceChannelLeasing;
using Remora.Discord.API.Abstractions.Rest;
using Remora.Discord.API.Abstractions.Results;
using Remora.Discord.API.Objects;
using Remora.Rest.Core;
using Remora.Rest.Results;

namespace Accord.Bot.RequestHandlers;

[RegisterTransient]
public class DeleteLeasedVoiceChannelHandler(
    IDiscordRestChannelAPI channelApi,
    VoiceChannelLeaseOccupancyTracker occupancyTracker)
    : IRequestHandler<DeleteLeasedVoiceChannelRequest, ServiceResponse>
{
    public async Task<ServiceResponse> Handle(
        DeleteLeasedVoiceChannelRequest request,
        CancellationToken cancellationToken)
    {
        // Someone may have joined while cleanup was loading the lease.
        if (request.OnlyIfEmpty && !occupancyTracker.CanDelete(request.DiscordChannelId))
            return ServiceResponse.Fail("The voice channel is occupied or occupancy is unknown.");

        var result = await channelApi.DeleteChannelAsync(
            new Snowflake(request.DiscordChannelId),
            "Leased voice channel released",
            cancellationToken);

        if (!result.IsSuccess && result.Error is not RestResultError<RestError>
            { Error.Code: { HasValue: true, Value: DiscordError.UnknownChannel } })
            return ServiceResponse.Fail("Failed to delete the voice channel. Please try again.");

        occupancyTracker.Forget(request.DiscordChannelId);
        return ServiceResponse.Ok();
    }
}
