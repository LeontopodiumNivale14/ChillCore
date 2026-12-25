using ChillCore.Logging;
using ChillCore.Services;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace ChillCore.IPC;

// Ported from ECommons (MIT, NightmareXIV).
// For using Dalamud's shared data (things that plugins share with each other by name)
//  - Holds onto what you've already grabbed, so you can call TryGet every frame and it's fine
//  - Lets go of everything on ChillCoreMain.Dispose, unless you told it to keep it
// Ex: IceSharedData.TryGet<HashSet<string>>("YesAlready.StopRequests", out var set)

public enum CreationMode
{
    /// <summary>Only reads what's already there. Lets go of it on dispose</summary>
    ReadOnly,
    /// <summary>Makes it if it's not there. Keeps it around after dispose</summary>
    CreateAndKeep,
    /// <summary>Makes it if it's not there. Lets go of it on dispose</summary>
    CreateAndRelinquish,
    /// <summary>Only reads what's already there. Keeps it around after dispose</summary>
    ReadAndKeep,
}

public class SharedDataNotReadyException(string name) : Exception($"Shared data {name} is not ready");

public static class IceSharedData
{
    private static readonly HashSet<string> Keep = [];
    private static readonly Dictionary<string, object> Cache = [];

    /// <summary>Gets the shared data (or makes it, depends on what <paramref name="mode"/> you use)</summary>
    /// <typeparam name="T">Needs to be a class, and ONLY one from .NET/Dalamud (so not one that you made)</typeparam>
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

    /// <summary>Same as <see cref="TryGet{T}"/>, but throws a <see cref="SharedDataNotReadyException"/> if it's not there</summary>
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
