using System;
using System.ComponentModel;
using System.Threading.Tasks;
using Accord.Bot.Helpers;
using Accord.Domain.Model;
using Accord.Services.Messaging;
using Accord.Services.RunOptions;
using Remora.Commands.Attributes;
using Remora.Discord.API.Abstractions.Objects;
using Remora.Discord.Commands.Attributes;
using Remora.Discord.Commands.Conditions;
using Remora.Discord.Commands.Feedback.Services;
using Remora.Results;

namespace Accord.Bot.CommandGroups;

public class RunOptionCommandGroup(IDispatcher dispatcher, FeedbackService feedbackService) : AccordCommandGroup
{
    [RequireDiscordPermission(DiscordPermission.Administrator), Command("configure"), Description("Configure an option for the bot"), Ephemeral]
    public async Task<IResult> Configure(RunOptionKey type, string value)
    {
        var response = await dispatcher.Send(new UpdateRunOptionRequest(type, value));

        if (response.Success)
        {
            return await feedbackService.SendContextualAsync($"{type} configuration updated to {value}");
        }

        return await feedbackService.SendContextualAsync(response.ErrorMessage);
    }
    
    [RequireDiscordPermission(DiscordPermission.Administrator), Command("configure-query"), Description("Query configuration for its current value"), Ephemeral]
    public async Task<IResult> Query(RunOptionKey type)
    {
        var response = await dispatcher.Send(new GetRunOptionRequest(type));
        return await feedbackService.SendContextualAsync($"{type}: {response}");
    }
}