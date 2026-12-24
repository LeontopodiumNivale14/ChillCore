using ChillCore.Logging;
using ChillCore.Services;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace ChillCore.IPC;

// Ported from ECommons (MIT, NightmareXIV).
// Wrapper over Dalamud's shared data (data shared between plugins by name).
//  - Caches what you've grabbed, so calling TryGet every frame is fine
//  - Relinquishes everything on ChillCoreMain.Dispose unless you asked to keep it
// Ex: IceSharedData.TryGet<HashSet<string>>("YesAlready.StopRequests", out var set)

public enum CreationMode
{
    /// <summary>Only read existing data. Released on dispose.</summary>
    ReadOnly,
    /// <summary>Create if missing. Kept alive after dispose.</summary>
    CreateAndKeep,
    /// <summary>Create if missing. Released on dispose.</summary>
    CreateAndRelinquish,
    /// <summary>Only read existing data. Kept alive after dispose.</summary>
    ReadAndKeep,
}

public class SharedDataNotReadyException(string name) : Exception($"Shared data {name} is not ready");

public static class IceSharedData
{
    private static readonly HashSet<string> Keep = [];
    private static readonly Dictionary<string, object> Cache = [];

    /// <summary>Gets existing shared data (or creates it, depending on <paramref name="mode"/>).</summary>
    /// <typeparam name="T">Reference type only, and only .NET/Dalamud types (not your own classes).</typeparam>
    public static bool TryGet<T>(string name, [NotNullWhen(true)] out T? data, CreationMode mode = CreationMode.ReadOnly, T? defaultValue = null) where T : class
    {
        if (Cache.TryGetValue(name, out var cached))
        {
            data = (T)cached;
            return true;
        }

        switch (mode)
        {
            case CreationMode.ReadOnly:
            case CreationMode.ReadAndKeep:
                if (Svc.PluginInterface.TryGetData<T>(name, out var found) && found != null)
                {
                    data = found;
                    Cache[name] = data;
                    if (mode == CreationMode.ReadAndKeep) Keep.Add(name);
                    return true;
                }
                break;
            case CreationMode.CreateAndRelinquish:
            case CreationMode.CreateAndKeep:
                data = Svc.PluginInterface.GetOrCreateData(name, () => defaultValue!);
                Cache[name] = data;
                if (mode == CreationMode.CreateAndKeep) Keep.Add(name);
                return true;
        }

        data = null;
        return false;
    }

    public static T GetOrCreate<T>(string name, T? defaultValue = null) where T : class
        => Get(name, CreationMode.CreateAndRelinquish, defaultValue);

    /// <summary>Like <see cref="TryGet{T}"/> but throws <see cref="SharedDataNotReadyException"/> if it isn't there.</summary>
    public static T Get<T>(string name, CreationMode mode = CreationMode.ReadOnly, T? defaultValue = null) where T : class
        => TryGet(name, out var data, mode, defaultValue) ? data : throw new SharedDataNotReadyException(name);

    internal static void Dispose()
    {
        foreach (var name in Cache.Keys)
        {
            if (Keep.Contains(name)) continue;
            try
            {
                Svc.PluginInterface.RelinquishData(name);
            }
            catch (Exception e)
            {
                e.Log();
            }
        }
        Cache.Clear();
        Keep.Clear();
    }
}
