using System.Threading;
using System.Threading.Tasks;
using Accord.Services.Messaging;
using Accord.Services.Permissions;

namespace Accord.Services.Tags;

public sealed record AddAliasRequest(string Name, string NewAlias, PermissionUser User) : IRequest<ServiceResponse>;

[RegisterTransient]
public class AddAliasHandler(TagService tagService) : IRequestHandler<AddAliasRequest, ServiceResponse>
{
    public async Task<ServiceResponse> Handle(AddAliasRequest request, CancellationToken cancellationToken)
    {
        return await tagService.AddAlias(request.Name, request.NewAlias, request.User);
    }
}
