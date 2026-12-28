using System;
using System.Threading;
using System.Threading.Tasks;
using Accord.Services.Messaging;

namespace Accord.Services.LinkPreviews;

public sealed record PreviewLabRazorFyiRequest(Uri Url) : IRequest<string?>;

[RegisterTransient]
internal class PreviewLabRazorFyiHandler : IRequestHandler<PreviewLabRazorFyiRequest, string?>
{
    public Task<string?> Handle(PreviewLabRazorFyiRequest request, CancellationToken cancellationToken)
    {
        return Task.FromResult(LabRazorFyiPreviewService.TryGetPreview(request.Url.Fragment));
    }
}
