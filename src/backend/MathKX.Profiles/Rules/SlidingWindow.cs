using System.Collections.Concurrent;

namespace MathKX.Profiles.Rules;

/// <summary>
/// Counts events per key over a sliding window, in memory (research R5). A key is blocked when the window holds
/// <c>limit</c> events, until <c>wait</c> after the last one, or, without a wait, until enough events leave the window.
/// Keys live only in this process and are never written anywhere. Reads <see cref="TimeProvider"/>.
/// </summary>
public sealed class SlidingWindow(TimeProvider time, int limit, TimeSpan window, TimeSpan? wait = null)
{
    /// <summary>How many records between sweeps of keys whose window is empty.</summary>
    private const int SweepEvery = 1024;

    private readonly ConcurrentDictionary<string, Queue<DateTimeOffset>> _events = new(StringComparer.Ordinal);
    private int _recordsSinceSweep;

    public bool IsBlocked(string key)
    {
        if (!_events.TryGetValue(key, out var events))
        {
            return false;
        }

        var now = time.GetUtcNow();
        lock (events)
        {
            Prune(events, now);
            if (events.Count < limit)
            {
                return false;
            }

            return wait is not { } pause || now < events.Last() + pause;
        }
    }

    public void Record(string key)
    {
        var now = time.GetUtcNow();
        while (true)
        {
            var events = _events.GetOrAdd(key, _ => new Queue<DateTimeOffset>());
            lock (events)
            {
                // A sweep may have removed this queue between the lookup and the lock; then take the new one.
                if (!_events.TryGetValue(key, out var current) || !ReferenceEquals(current, events))
                {
                    continue;
                }

                Prune(events, now);
                events.Enqueue(now);
                break;
            }
        }

        if (Interlocked.Increment(ref _recordsSinceSweep) >= SweepEvery)
        {
            Interlocked.Exchange(ref _recordsSinceSweep, 0);
            Sweep(now);
        }
    }

    private void Prune(Queue<DateTimeOffset> events, DateTimeOffset now)
    {
        while (events.Count > 0 && events.Peek() <= now - window)
        {
            events.Dequeue();
        }
    }

    /// <summary>Forgets keys with nothing left in their window, so the memory held stays bounded.</summary>
    private void Sweep(DateTimeOffset now)
    {
        foreach (var (key, events) in _events)
        {
            lock (events)
            {
                Prune(events, now);
                if (events.Count == 0)
                {
                    _events.TryRemove(new KeyValuePair<string, Queue<DateTimeOffset>>(key, events));
                }
            }
        }
    }
}
