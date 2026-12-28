using System.Threading;
using System.Threading.Tasks;
using Accord.Domain.Model;
using Accord.Services.Messaging;

namespace Accord.Services.RunOptions;

public sealed record GetRunOptionRequest(RunOptionKey Key) : IRequest<string>;

[RegisterTransient]
internal class GetRunOptionHandler(RunOptionService runOptionService) : IRequestHandler<GetRunOptionRequest, string>
{
    public async Task<string> Handle(GetRunOptionRequest request, CancellationToken cancellationToken)
    {
        return await runOptionService.GetOption<string>(request.Key);
    }
}