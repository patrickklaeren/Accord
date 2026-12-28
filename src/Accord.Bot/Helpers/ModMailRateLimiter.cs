using System;
using System.Threading;
using LazyCache;

namespace Accord.Bot.Helpers;

[RegisterSingleton]
public sealed class ModMailRateLimiter(IAppCache cache)
{
    private readonly Lock _lock = new();

    public bool TryAcquire(ulong userId, out DateTimeOffset retryAt)
    {
        var key = $"{nameof(ModMailRateLimiter)}/{userId}";
        lock (_lock)
        {
            var now = DateTimeOffset.UtcNow;
            retryAt = cache.Get<DateTimeOffset>(key);
            if (retryAt > now)
                return false;

            retryAt = now.AddMinutes(2);
            cache.Add(key, retryAt, retryAt);
            return true;
        }
    }
}
