using System.Collections.Generic;

namespace ChillCore.Throttlers;

// Grabbed from: https://github.com/NightmareXIV/ECommons
// First call initially returns true,
// then false until the interval has passed.

// Inversely, good way for me to just throttle and return false immediately
// If it's not active [Ex. if (!Ezthrottle.Throttle) return false
// That way the whole function is throttled instead of adding it to every single thing...
public static class IceThrottler
{
    private static readonly IceThrottler<string> Throttler = new();

    public static IReadOnlyCollection<string> ThrottleNames => Throttler.ThrottleNames;
    public static bool Throttle(string name, TimeSpan ts, bool reThrottle = false) => Throttler.Throttle(name, ts, reThrottle);
    public static bool Throttle(string name, int miliseconds = 500, bool rethrottle = false) => Throttler.Throttle(name, miliseconds, rethrottle);
    public static void Reset(string name) => Throttler.Reset(name);
    public static bool Check(string name) => Throttler.Check(name);
    public static long GetRemainingTime(string name, bool allowNegative = false) => Throttler.GetRemainingTime(name, allowNegative);
    public static void Clear() => Throttler.Clear();
}

public class IceThrottler<T> where T : notnull
{
    private readonly Dictionary<T, long> throttlers = [];
    public IReadOnlyCollection<T> ThrottleNames => throttlers.Keys;

    public bool Throttle(T name, TimeSpan ts, bool reThrottle = false) => Throttle(name, (int)ts.TotalMilliseconds, reThrottle);

    public bool Throttle(T name, int miliseconds = 500, bool rethrottle = false)
    {
        var now = Environment.TickCount64;
        if (!throttlers.TryGetValue(name, out var until) || now > until)
        {
            throttlers[name] = now + miliseconds;
            return true;
        }
        if (rethrottle)
            throttlers[name] = now + miliseconds;
        return false;
    }

    public void Reset(T name) => throttlers.Remove(name);

    public bool Check(T name) => !throttlers.TryGetValue(name, out var until) || Environment.TickCount64 > until;

    public long GetRemainingTime(T name, bool allowNegative = false)
    {
        if (!throttlers.TryGetValue(name, out var until))
            return allowNegative ? -Environment.TickCount64 : 0;
        var ret = until - Environment.TickCount64;
        return allowNegative ? ret : Math.Max(ret, 0);
    }

    public void Clear() => throttlers.Clear();
}
