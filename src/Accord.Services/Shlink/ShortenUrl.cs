using System.Threading;
using System.Threading.Tasks;
using Accord.Services.Messaging;
using Accord.Services.Permissions;

namespace Accord.Services.Shlink;

public sealed record ShortenUrlRequest(PermissionUser User, string Url) : IRequest<ServiceResponse<string>>;

[RegisterTransient]
public class ShortenUrlHandler(ShlinkApiService shlinkApiService) 
    : IRequestHandler<ShortenUrlRequest, ServiceResponse<string>>
{
    public async Task<ServiceResponse<string>> Handle(ShortenUrlRequest request, CancellationToken cancellationToken)
    {
        return await shlinkApiService.CreateLink(request.User, request.Url);
    }
}