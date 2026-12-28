using System.Collections.Generic;
using System.Threading;

namespace Accord.Bot.Helpers;

[RegisterSingleton]
public sealed class VoiceChannelLeaseOccupancyTracker
{
    private readonly Lock _gate = new();
    private readonly Dictionary<ulong, ulong> _channelByUser = [];
    private readonly HashSet<ulong> _occupiedSinceSeed = [];
    private bool _seeded;

    public bool IsReady
    {
        get
        {
            lock (_gate)
                return _seeded;
        }
    }

    public void Invalidate()
    {
        lock (_gate)
            _seeded = false;
    }

    public void Seed(IEnumerable<(ulong UserId, ulong ChannelId)> occupants)
    {
        lock (_gate)
        {
            _seeded = false;
            _channelByUser.Clear();
            _occupiedSinceSeed.Clear();
            foreach (var (userId, channelId) in occupants)
            {
                _channelByUser[userId] = channelId;
                _occupiedSinceSeed.Add(channelId);
            }
            _seeded = true;
        }
    }

    // Track the guild, including joins received before a newly created lease is saved.
    public void ApplyVoiceState(ulong userId, ulong? channelId)
    {
        lock (_gate)
        {
            if (channelId is { } id)
            {
                _channelByUser[userId] = id;
                _occupiedSinceSeed.Add(id);
            }
            else
            {
                _channelByUser.Remove(userId);
            }
        }
    }

    public bool CanDelete(ulong channelId, bool requirePreviousOccupant = false)
    {
        lock (_gate)
            return _seeded && !_channelByUser.ContainsValue(channelId)
                && (!requirePreviousOccupant || _occupiedSinceSeed.Contains(channelId));
    }

    public void Forget(ulong channelId)
    {
        lock (_gate)
            _occupiedSinceSeed.Remove(channelId);
    }
}
