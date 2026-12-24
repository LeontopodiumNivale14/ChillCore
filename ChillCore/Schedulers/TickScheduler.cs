using ChillCore.Logging;
using ChillCore.Services;

namespace ChillCore.Schedulers;

// Ported from ECommons (MIT, NightmareXIV).
// Runs an action once on the framework thread, optionally after a delay. Disposes itself after running.
// Ex: new TickScheduler(Load);          -> runs Load next framework tick
//     new TickScheduler(DoThing, 2000); -> runs DoThing ~2s from now

public sealed class TickScheduler : IDisposable
{
    private readonly long ExecuteAt;
    private readonly Action Action;
    public bool Disposed { get; private set; } = false;

    public TickScheduler(Action function, long delayMS = 0)
    {
        ExecuteAt = Environment.TickCount64 + delayMS;
        Action = function;
        Svc.Framework.Update += Execute;
    }

    public void Dispose()
    {
        if (!Disposed)
            Svc.Framework.Update -= Execute;
        Disposed = true;
    }

    private void Execute(IFramework _)
    {
        if (Environment.TickCount64 < ExecuteAt) return;
        try
        {
            Action();
        }
        catch (Exception e)
        {
            IceLog.Error($"{e.Message}\n{e.StackTrace ?? ""}");
        }
        Dispose();
    }
}
