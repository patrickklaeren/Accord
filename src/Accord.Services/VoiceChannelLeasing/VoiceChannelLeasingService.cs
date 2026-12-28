using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Accord.Domain;
using Accord.Domain.Model;
using Accord.Services.Messaging;
using Accord.Services.Permissions;
using Accord.Services.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Accord.Services.VoiceChannelLeasing;

[RegisterScoped]
public class VoiceChannelLeasingService(AccordContext db,
    UserService userService,
    UserPermissionService userPermissionService,
    IDispatcher dispatcher,
    ILogger<VoiceChannelLeasingService> logger)
{
    public const int MIN_USER_LIMIT = 2;
    public const int MAX_USER_LIMIT = 99;

    public async Task<ServiceResponse<VoiceChannelLeaseDto>> LeaseChannel(
        PermissionUser forUser,
        ulong discordGuildId,
        string channelName,
        int? maxUsers,
        CancellationToken cancellationToken)
    {
        if (!await userPermissionService.HasPermission(forUser, PermissionType.CanLeaseVoiceChannels))
        {
            return ServiceResponse.Fail<VoiceChannelLeaseDto>("You do not have permission to lease voice channels");
        }

        if (string.IsNullOrWhiteSpace(channelName))
        {
            return ServiceResponse.Fail<VoiceChannelLeaseDto>("A channel name is required");
        }

        if (maxUsers is not null && (maxUsers < MIN_USER_LIMIT || maxUsers > MAX_USER_LIMIT))
        {
            return ServiceResponse.Fail<VoiceChannelLeaseDto>($"The maximum number of users must be between {MIN_USER_LIMIT} and {MAX_USER_LIMIT}");
        }

        await userService.EnsureUserExists(forUser.DiscordUserId, cancellationToken);

        // Reserve the owner's lease before calling Discord. The transaction keeps
        // the unfinished row invisible to cleanup and rolls back if creation fails.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var lease = new VoiceChannelLease
        {
            OwnerUserId = forUser.DiscordUserId,
            DiscordGuildId = discordGuildId,
            ChannelName = channelName.Trim(),
            MaxUsers = maxUsers,
            CreatedDateTime = DateTimeOffset.UtcNow,
        };
        db.VoiceChannelLeases.Add(lease);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "IX_VoiceChannelLeases_OwnerUserId" })
        {
            // Only the unsaved reservation is tracked here. The existing lease belongs to another request.
            db.VoiceChannelLeases.Remove(lease);
            return ServiceResponse.Fail<VoiceChannelLeaseDto>("You already have an active leased voice channel");
        }

        var created = await dispatcher.Send(
            new CreateLeasedVoiceChannelRequest(discordGuildId, lease.OwnerUserId, lease.ChannelName, maxUsers),
            cancellationToken);

        if (created.Failure)
            return ServiceResponse.Fail<VoiceChannelLeaseDto>(created.ErrorMessage);

        lease.DiscordChannelId = created.Value!.ChannelId;
        lease.DiscordCategoryId = created.Value.ParentCategoryId ?? 0;
        lease.CreatedDateTime = DateTimeOffset.UtcNow;

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await RemoveUnrecordedChannel(lease.DiscordChannelId);
            throw;
        }

        return ServiceResponse.Ok(ToDto(lease));
    }

    private async Task RemoveUnrecordedChannel(ulong channelId)
    {
        // The command may already have been cancelled when persistence failed.
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        try
        {
            var result = await dispatcher.Send(
                new DeleteLeasedVoiceChannelRequest(channelId, OnlyIfEmpty: false), timeout.Token);
            if (result.Failure)
                logger.LogError("Failed to remove unrecorded voice channel {ChannelId}: {Error}", channelId, result.ErrorMessage);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to remove unrecorded voice channel {ChannelId}", channelId);
        }
    }

    public async Task<ServiceResponse<VoiceChannelLeaseDto>> DisbandOwnedChannel(
        PermissionUser forUser,
        CancellationToken cancellationToken)
    {
        var lease = await db.VoiceChannelLeases.AsNoTracking()
            .SingleOrDefaultAsync(x => x.OwnerUserId == forUser.DiscordUserId, cancellationToken);

        if (lease is null)
            return ServiceResponse.Fail<VoiceChannelLeaseDto>("You do not have an active leased voice channel");

        var result = await CloseLease(lease, onlyIfEmpty: false, cancellationToken);
        return result.Success
            ? ServiceResponse.Ok(ToDto(lease))
            : ServiceResponse.Fail<VoiceChannelLeaseDto>(result.ErrorMessage);
    }

    public async Task<IReadOnlyList<VoiceChannelLeaseDto>> GetActiveLeases(CancellationToken cancellationToken)
    {
        return await db.VoiceChannelLeases
            .Select(x => new VoiceChannelLeaseDto(x.Id, x.DiscordChannelId, x.ChannelName, x.CreatedDateTime))
            .ToListAsync(cancellationToken);
    }

    public async Task<ServiceResponse> CloseEmptyLease(int leaseId, CancellationToken cancellationToken)
    {
        var lease = await db.VoiceChannelLeases.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == leaseId, cancellationToken);

        return lease is null
            ? ServiceResponse.Ok()
            : await CloseLease(lease, onlyIfEmpty: true, cancellationToken);
    }

    private async Task<ServiceResponse> CloseLease(
        VoiceChannelLease lease,
        bool onlyIfEmpty,
        CancellationToken cancellationToken)
    {
        var result = await dispatcher.Send(
            new DeleteLeasedVoiceChannelRequest(lease.DiscordChannelId, onlyIfEmpty), cancellationToken);

        if (result.Failure)
            return result;

        // Disband and cleanup may race. Never delete a replacement lease for this owner.
        await db.VoiceChannelLeases.Where(x => x.Id == lease.Id).ExecuteDeleteAsync(cancellationToken);
        return ServiceResponse.Ok();
    }

    private static VoiceChannelLeaseDto ToDto(VoiceChannelLease lease)
    {
        return new VoiceChannelLeaseDto(
            lease.Id,
            lease.DiscordChannelId,
            lease.ChannelName,
            lease.CreatedDateTime);
    }
}

public sealed record VoiceChannelLeaseDto(
    int Id,
    ulong DiscordChannelId,
    string ChannelName,
    DateTimeOffset CreatedDateTime);
