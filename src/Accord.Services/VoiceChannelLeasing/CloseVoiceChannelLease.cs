using System.Threading;
using System.Threading.Tasks;
using Accord.Services.Messaging;

namespace Accord.Services.VoiceChannelLeasing;

public sealed record CloseVoiceChannelLeaseRequest(int LeaseId) : IRequest<ServiceResponse>;

[RegisterTransient]
internal class CloseVoiceChannelLeaseHandler(VoiceChannelLeasingService voiceChannelLeasingService)
    : IRequestHandler<CloseVoiceChannelLeaseRequest, ServiceResponse>
{
    public Task<ServiceResponse> Handle(
        CloseVoiceChannelLeaseRequest request,
        CancellationToken cancellationToken)
    {
        return voiceChannelLeasingService.CloseEmptyLease(request.LeaseId, cancellationToken);
    }
}
