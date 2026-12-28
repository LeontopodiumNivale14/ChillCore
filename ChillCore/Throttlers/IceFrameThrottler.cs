using ChillCore.Services;
using System.Collections.Generic;

namespace ChillCore.Throttlers;

// Ported from ECommons' FrameThrottler (MIT, NightmareXIV)
// Same thing as IceThrottler, except it's counting frames instead of ms
// Ex: if (IceFrameThrottler.Throttle("Clicking yes", 10)) -> true once, then false until 10 frames have gone by

public static class IceFrameThrottler
{
    private static readonly IceFrameThrottler<string> Throttler = new();

    public static IReadOnlyCollection<string> ThrottleNames => Throttler.ThrottleNames;

    public static bool Throttle(string name, int frames = 60, bool rethrottle = false) => Throttler.Throttle(name, frames, rethrottle);
    public static void Reset(string name) => Throttler.Reset(name);
    /// <summary>True if it's ready to go again. This does NOT start the throttle</summary>
    public static bool Check(string name) => Throttler.Check(name);
    public static long GetRemainingFrames(string name, bool allowNegative = false) => Throttler.GetRemainingFrames(name, allowNegative);
    public static void Clear() => Throttler.Clear();
}

/// <summary>In case you want to use something other than a string for the name</summary>
public class IceFrameThrottler<T> where T : notnull
{
    private readonly Dictionary<T, long> throttlers = [];
    private static long CurrentFrame => (long)Svc.PluginInterface.UiBuilder.FrameCount;

    public IReadOnlyCollection<T> ThrottleNames => throttlers.Keys;

    public bool Throttle(T name, int frames = 60, bool rethrottle = false)
    {
        var now = CurrentFrame;
        if (!throttlers.TryGetValue(name, out var until) || now > until)
        {
            throttlers[name] = now + frames;
            return true;
        }

        if (rethrottle)
            throttlers[name] = now + frames;
        return false;
    }

    public void Reset(T name) => throttlers.Remove(name);

    public bool Check(T name) => !throttlers.TryGetValue(name, out var until) || CurrentFrame > until;

    public long GetRemainingFrames(T name, bool allowNegative = false)
    {
        if (!throttlers.TryGetValue(name, out var until))
            return allowNegative ? -CurrentFrame : 0;
        var ret = until - CurrentFrame;
        return allowNegative ? ret : Math.Max(ret, 0);
    }

    public void Clear() => throttlers.Clear();
}
