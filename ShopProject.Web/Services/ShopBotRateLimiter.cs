using System.Collections.Concurrent;

namespace ShopProject.Web.Services;

public sealed class ShopBotRateLimiter : IShopBotRateLimiter
{
    private sealed class Bucket { public Queue<DateTime> Times { get; } = new(); public DateTime LastSeenUtc { get; set; } }
    private readonly ConcurrentDictionary<string, Bucket> _requests = new(StringComparer.Ordinal);
    public bool TryAcquire(string identity, int limit, DateTime utcNow)
    {
        var bucket = _requests.GetOrAdd(identity, _ => new Bucket());
        lock (bucket)
        {
            var queue = bucket.Times;
            while (queue.Count > 0 && queue.Peek() <= utcNow.AddMinutes(-1)) queue.Dequeue();
            bucket.LastSeenUtc = utcNow;
            if (queue.Count >= Math.Clamp(limit, 1, 60)) return false;
            queue.Enqueue(utcNow);
        }
        if (_requests.Count > 10000)
            foreach (var entry in _requests)
                lock (entry.Value)
                    if (entry.Value.LastSeenUtc < utcNow.AddMinutes(-2)) _requests.TryRemove(entry.Key, out _);
        return true;
    }
}
