using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Accord.Services.Messaging;

namespace Accord.Services.PromotionCampaigns;

public sealed record GetActivePromotionCampaignsRequest : IRequest<IReadOnlyList<ActivePromotionCampaignDto>>;

[RegisterTransient]
internal class GetActivePromotionCampaignsHandler(PromotionCampaignService promotionCampaignService)
    : IRequestHandler<GetActivePromotionCampaignsRequest, IReadOnlyList<ActivePromotionCampaignDto>>
{
    public async Task<IReadOnlyList<ActivePromotionCampaignDto>> Handle(
        GetActivePromotionCampaignsRequest request,
        CancellationToken cancellationToken)
    {
        return await promotionCampaignService.GetActiveCampaigns(cancellationToken);
    }
}
