using ChillCore.Logging;
using ChillCore.Services;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace ChillCore.Configuration;

// Saving the config without making the game wait on your disk
// Turning it into json still needs to happen on the game thread, because that's where the ui is changing it
// (do it anywhere else and you can get "collection was modified", or save a config that's only half updated)
// So the only part that gets thrown into the background is actually writing the file

public static partial class IceConfig
{
    private static readonly object DebounceLock = new();
    private static readonly object WriteLock = new();
    private static CancellationTokenSource? SaveCts;

    // Every save gets a number. If two of them finish out of order, then the older one doesn't get to overwrite the newer one
    private static long LatestSnapshot;
    private static long WrittenSnapshot;

    /// <summary>
    /// For things that change a lot at once (sliders, typing, drag + drop). Waits until <paramref name="delayMs"/> after the last change, then does one save <br></br>
    /// Writes the file in the background, and can be called from any thread
    /// </summary>
    public static void SaveDebounced(int delayMs = 500)
    {
        if (Config == null) return;

        CancellationTokenSource cts;
        lock (DebounceLock)
        {
            SaveCts?.Cancel();
            SaveCts = cts = new CancellationTokenSource();
        }

        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(delayMs, cts.Token).ConfigureAwait(false);
                await Svc.Framework.RunOnFrameworkThread(() =>
                {
                    lock (DebounceLock)
                    {
                        if (cts.IsCancellationRequested) return;
                        SaveCts = null;
                    }
                    SaveDefault(writeAsync: true);
                }).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // Newer save took over for this one
            }
            catch (Exception e)
            {
                e.Log();
            }
        });
    }

    /// <summary>
    /// If there's a save still waiting (or one that hasn't made it to the disk yet), write it right now. ChillCoreMain.Dispose() already does this for you
    /// </summary>
    public static void FlushPendingSave()
    {
        var waiting = CancelPendingSave();
        if (waiting || Interlocked.Read(ref WrittenSnapshot) < Interlocked.Read(ref LatestSnapshot))
            SaveDefault(writeAsync: false);
    }

    private static bool CancelPendingSave()
    {
        lock (DebounceLock)
        {
            var waiting = SaveCts != null;
            SaveCts?.Cancel();
            SaveCts = null;
            return waiting;
        }
    }

    private static void SaveDefault(bool writeAsync)
    {
        if (Config == null) return;

        WasCalled = true;
        var factory = DefaultSerializationFactory;
        var data = factory.Serialize(Config, true) ?? throw new NullReferenceException("Config serialized to null");
        var path = DefaultConfigurationFileName;
        var snapshot = Interlocked.Increment(ref LatestSnapshot);

        if (writeAsync)
            Task.Run(() => WriteSnapshot(factory, path, data, snapshot));
        else
            WriteSnapshot(factory, path, data, snapshot);

        if (OnSave != null)
            GenericHelpers.Safe(OnSave.Invoke);
    }

    private static void WriteSnapshot(ISerializationFactory factory, string path, string data, long snapshot)
    {
        try
        {
            lock (WriteLock)
            {
                if (snapshot <= WrittenSnapshot) return; // something newer already got saved

                factory.WriteFile(path, data);
                Interlocked.Exchange(ref WrittenSnapshot, snapshot);
            }
        }
        catch (Exception e)
        {
            e.Log();
        }
    }
}
