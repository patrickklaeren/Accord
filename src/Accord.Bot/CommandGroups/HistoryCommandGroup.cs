using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Accord.Bot.Helpers;
using Accord.Services.Messaging;
using Accord.Services.UserBotMessages;
using Accord.Services.UserHistories;
using Humanizer;
using Remora.Commands.Attributes;
using Remora.Discord.API.Abstractions.Objects;
using Remora.Discord.API.Objects;
using Remora.Discord.Commands.Contexts;
using Remora.Discord.Commands.Feedback.Messages;
using Remora.Discord.Commands.Feedback.Services;
using Remora.Discord.Pagination;
using Remora.Discord.Pagination.Extensions;
using Remora.Results;

namespace Accord.Bot.CommandGroups;

[Group("history")]
public class HistoryCommandGroup(ICommandContext commandContext, 
    PermissionUserFactory permissionUserFactory,
    IDispatcher dispatcher,
    FeedbackService feedbackService,
    ThumbnailHelper thumbnailHelper) 
    : AccordCommandGroup
{
    [Command("get"), Description("Get a single history record")]
    public async Task<IResult> Get(int noteId)
    {
        var history = await dispatcher.Send(new GetUserHistoryRequest(noteId));

        if (history is null)
        {
            return await SendHistoryMessageAsync([new Embed(Description: $"Record #{noteId:0000} not found")]);
        }
        
        var addedByMention = DiscordFormatter.UserIdToMention(history.AddedByUserId);
        var againstMention = DiscordFormatter.UserIdToMention(history.TargetUserId);
        var timestamp = history.AddedDateTime.ToTimeMarkdown();

        var fields = new List<IEmbedField>
        {
            new EmbedField("Against", againstMention),
            new EmbedField(" By", $"{addedByMention} on {timestamp}")
        };

        var embed = new Embed(
            Title: $"{history.Type.Humanize()} #{noteId:0000}",
            Description: history.Content,
            Fields: fields
        );

        return await SendHistoryMessageAsync([embed]);
    }
    
    [Command("delete"), Description("Delete a note from history")]
    public async Task<IResult> Delete(int noteId)
    {
        var user = await commandContext.ToPermissionUser(permissionUserFactory);

        var response = await dispatcher.Send(new DeleteUserHistoryRequest(noteId, user));

        await response.GetAction(
            async () => await feedbackService.SendContextualAsync($"Note #{noteId:0000} removed from history"),
            async () => await feedbackService.SendContextualAsync(response.ErrorMessage)
        );

        return Result.FromSuccess();
    }
    
    [Command("list"), Description("List all history for a user")]
    public async Task<IResult> List(IUser user)
    {
        var response = await dispatcher.Send(new GetUserHistoriesRequest(user.ID.Value));

        if (!response.Any())
        {
            return await SendHistoryMessageAsync([new Embed(Description: "No history notes for this user")]);
        }

        var pages = BuildPages(response, user);

        return await SendHistoryMessageAsync(pages);
    }

    private async Task<IResult> SendHistoryMessageAsync(IReadOnlyList<Embed> pages)
    {
        var proxy = commandContext.GetCommandProxy();

        var message = await feedbackService.SendContextualPaginatedMessageAsync(
            proxy.UserId,
            pages,
            appearance: PaginatedAppearanceOptions.Default with
            {
                Close = new ButtonComponent(ButtonComponentStyle.Danger, Label: "Close"),
                Help = null
            },
            options: new FeedbackMessageOptions(AllowedMentions: new AllowedMentions(Parse: new List<MentionType>()))
        );

        if (message.IsSuccess)
        {
            await dispatcher.Publish(new AddUserBotMessageRequest(message.Entity.ID.Value,
                message.Entity.ChannelID.Value, proxy.UserId.Value));
        }

        return message;
    }

    private IReadOnlyList<Embed> BuildPages(IReadOnlyCollection<UserHistoryDto> histories, IUser user)
    {
        const int PAGE_SIZE = 5;
        var pageCount = (int)Math.Ceiling(histories.Count / (double)PAGE_SIZE);
        
        var pages = new List<Embed>(pageCount);
        
        var userAvatar = thumbnailHelper.GetAvatar(user);

        for (var page = 0; page < pageCount; page++)
        {
            var pageHistories = histories
                .Skip(page * PAGE_SIZE)
                .Take(PAGE_SIZE)
                .ToList();

            var description = new StringBuilder();

            foreach (var history in pageHistories)
            {
                var addedByMention = DiscordFormatter.UserIdToMention(history.AddedByUserId);
                var typeLabel = history.Type.Humanize();
                var timestamp = history.AddedDateTime.ToTimeMarkdown();

                description.AppendLine($"`#{history.Id}` {typeLabel} by {addedByMention} on {timestamp}");
                description.AppendLine(history.Content.Truncate(200, "..."));
                description.AppendLine();
            }

            pages.Add(new Embed(
                Author: new EmbedAuthor(user.Username, IconUrl: userAvatar.Url),
                Description: description.ToString().TrimEnd(),
                Footer: new EmbedFooter($"Page {page + 1} of {pageCount} · {histories.Count} total notes")
            ));
        }

        return pages;
    }
}
