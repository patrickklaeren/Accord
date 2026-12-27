using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Accord.Domain;
using Accord.Domain.Model;
using Accord.Services.ChannelFlags;
using Accord.Services.Messaging;
using Accord.Services.Starboard;
using Microsoft.EntityFrameworkCore;

namespace Accord.Services.UserMessages;

public sealed record DeleteMessageRequest(ulong DiscordMessageId) : IRequest;

[RegisterTransient]
internal class DeleteMessageHandler(
    AccordContext db,
    StarboardService starboardService,
    ChannelFlagService channelFlagService,
    IDispatcher dispatcher) : IRequestHandler<DeleteMessageRequest>
{
    public async Task Handle(DeleteMessageRequest request, CancellationToken cancellationToken)
    {
        var message = await db.UserMessages
            .SingleOrDefaultAsync(x => x.Id == request.DiscordMessageId, cancellationToken: cancellationToken);

        if (message is null)
        {
            return;
        }

        if (!await channelFlagService.ChannelHasFlag(message.DiscordChannelId, ChannelFlagType.DoNotLogMessages, cancellationToken))
        {
            await dispatcher.Publish(new RelayMessageDeleteToDiscord(request.DiscordMessageId,
                    message.DiscordChannelId,
                    message.UserId,
                    message.Content,
                    message.AttachmentsDetail),
                cancellationToken);
        }

        db.UserMessages.Remove(message);
        await db.SaveChangesAsync(cancellationToken);

        await starboardService.DeleteStarboardEntriesForMessage(request.DiscordMessageId, cancellationToken);
    }
}