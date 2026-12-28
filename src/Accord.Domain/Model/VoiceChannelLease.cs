using System;
using Microsoft.EntityFrameworkCore;

namespace Accord.Domain.Model;

[Index(nameof(OwnerUserId), IsUnique = true)]
public class VoiceChannelLease
{
    public int Id { get; set; }

    public ulong OwnerUserId { get; set; }
    public User? OwnerUser { get; set; }

    public ulong DiscordGuildId { get; set; }
    public ulong DiscordCategoryId { get; set; }
    public ulong DiscordChannelId { get; set; }
    public string ChannelName { get; set; } = null!;
    public int? MaxUsers { get; set; }

    public DateTimeOffset CreatedDateTime { get; set; }
}
