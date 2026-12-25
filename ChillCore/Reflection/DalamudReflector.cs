using ChillCore.Logging;
using ChillCore.Schedulers;
using ChillCore.Services;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.Loader;
using System.Threading.Tasks;

namespace ChillCore.Reflection;

// Ported subset of ECommons' DalamudReflector (MIT, NightmareXIV).
// This uses reflection to get to the internal Dalamud stuff, so it CAN break whenever Dalamud updates
// If it does, it just logs it + returns false/null instead of throwing
//
// What you'll mostly use this for:
//   DalamudReflector.TryGetDalamudPlugin("Artisan", out var artisan)  // is it loaded? (this gets cached)
//   if (!DalamudReflector.HasRepo(url)) { DalamudReflector.AddRepo(url, true); DalamudReflector.SaveDalamudConfig(); }
//   await DalamudReflector.AddPlugin(url, "InternalName");

public static class DalamudReflector
{
    private sealed record CachedPluginEntry(object Plugin, AssemblyLoadContext? Context);
    private readonly record struct CapturedPluginState(string InternalName, Version Version, bool IsLoaded);

    private static readonly Dictionary<string, CachedPluginEntry> PluginCache = [];
    private static readonly List<Action> OnPluginsChangedActions = [];
    private static CapturedPluginState[] PrevInstalledPluginState = [];
    private static bool IsMonitoring = false;

    #region Services
    private static Assembly DalamudAssembly => Svc.PluginInterface.GetType().Assembly;

    /// <summary>Gets one of Dalamud's internal services, ex: "Dalamud.Plugin.Internal.PluginManager"</summary>
    public static object GetService(string serviceFullName)
    {
        return DalamudAssembly
            .GetType("Dalamud.Service`1", true)!
            .MakeGenericType(DalamudAssembly.GetType(serviceFullName, true)!)
            .GetMethod("Get")!
            .Invoke(null, null)!;
    }

    public static object GetPluginManager() => GetService("Dalamud.Plugin.Internal.PluginManager");
    private static object GetDalamudConfiguration() => GetService("Dalamud.Configuration.Internal.DalamudConfiguration");
    #endregion

    #region Plugins
    /// <summary>Runs <paramref name="actions"/> whenever a plugin is installed/loaded/removed. Also starts watching for it</summary>
    public static void RegisterOnInstalledPluginsChangedEvents(params Action[] actions)
    {
        StartMonitoring();
        OnPluginsChangedActions.AddRange(actions);
    }

    /// <summary>True if the plugin is installed AND loaded. Goes by the internal name (this one uses the public api, so no reflection)</summary>
    public static bool HasPlugin(string internalName)
        => Svc.PluginInterface.InstalledPlugins.Any(x => x.InternalName == internalName && x.IsLoaded);

    public static bool TryGetDalamudPlugin(string internalName, out object? instance, bool suppressErrors = false, bool ignoreCache = false)
        => TryGetDalamudPlugin(internalName, out instance, out _, suppressErrors, ignoreCache);

    /// <summary>Gets the main class of another plugin (and its load context). Stays cached until the plugin list changes</summary>
    public static bool TryGetDalamudPlugin(string internalName, out object? instance, out AssemblyLoadContext? context, bool suppressErrors = false, bool ignoreCache = false)
    {
        if (!ignoreCache)
        {
            StartMonitoring();
            if (PluginCache.TryGetValue(internalName, out var entry))
            {
                instance = entry.Plugin;
                context = entry.Context;
                return true;
            }
        }

        instance = null;
        context = null;
        try
        {
            var pluginManager = GetPluginManager();
            var installedPlugins = (IList)pluginManager.GetFoP("InstalledPlugins")!;
            foreach (var t in installedPlugins)
            {
                if ((string?)t.GetFoP("InternalName") != internalName) continue;
                var plugin = t.GetFoP("instance");
                if (plugin == null)
                {
                    IceLog.Verbose($"[DalamudReflector] Found requested plugin {internalName} but it was null");
                    continue;
                }
                instance = plugin;
                context = t.GetFoP("loader")?.GetFoP<AssemblyLoadContext>("context");
                if (!ignoreCache) PluginCache[internalName] = new(plugin, context);
                return true;
            }
            return false;
        }
        catch (Exception e)
        {
            if (!suppressErrors)
                IceLog.Error($"[DalamudReflector] Can't find {internalName} plugin: {e.Message}\n{e.StackTrace}");
            return false;
        }
    }

    private static void StartMonitoring()
    {
        if (IsMonitoring) return;
        IsMonitoring = true;
        IceLog.Information("[DalamudReflector] Starting to monitor plugins for changes...");
        Svc.Framework.Update += MonitorPlugins;
    }

    private static void MonitorPlugins(IFramework framework)
    {
        var current = Svc.PluginInterface.InstalledPlugins.Select(x => new CapturedPluginState(x.InternalName, x.Version, x.IsLoaded)).ToArray();
        if (current.SequenceEqual(PrevInstalledPluginState)) return;
        PrevInstalledPluginState = current;
        IceLog.Verbose("[DalamudReflector] Installed plugins changed");
        _ = new TickScheduler(() =>
        {
            PluginCache.Clear();
            foreach (var x in OnPluginsChangedActions)
                GenericHelpers.Safe(x);
        });
    }
    #endregion

    #region Repos / Installing
    /// <summary>True if this repo is already in the person's Dalamud settings</summary>
    public static bool HasRepo(string repoURL)
    {
        try
        {
            if (GetDalamudConfiguration().GetFoP("ThirdRepoList") is IEnumerable repoList)
                foreach (var r in repoList)
                    if (IsSameRepoUrl((string?)r.GetFoP("Url"), repoURL))
                        return true;
        }
        catch (Exception e)
        {
            IceLog.Error($"[DalamudReflector] HasRepo failed: {e.Message}");
        }
        return false;
    }

    /// <summary>Adds the repo to the Dalamud settings if it's not there. Make sure to call <see cref="SaveDalamudConfig"/> after</summary>
    public static void AddRepo(string repoURL, bool enabled)
    {
        if (HasRepo(repoURL)) return;
        var conf = GetDalamudConfiguration();
        var repo = Activator.CreateInstance(DalamudAssembly.GetType("Dalamud.Configuration.ThirdPartyRepoSettings", true)!)!;
        repo.SetFoP("Url", repoURL);
        repo.SetFoP("IsEnabled", enabled);
        conf.GetFoP<IList>("ThirdRepoList")!.Add(repo);
    }

    private static bool IsSameRepoUrl(string? a, string? b)
        => string.Equals(a?.Trim().TrimEnd('/'), b?.Trim().TrimEnd('/'), StringComparison.OrdinalIgnoreCase);

    /// <summary>Downloads the list of plugins from a repo (these are RemotePluginManifest). Null if it didn't work</summary>
    public static async Task<List<object>?> GetPluginMaster(string masterURL)
    {
        try
        {
            var httpClient = GetService("Dalamud.Networking.Http.HappyHttpClient");
            var repoType = DalamudAssembly.GetType("Dalamud.Plugin.Internal.Types.PluginRepository", true)!;
            var repo = Activator.CreateInstance(repoType, httpClient, masterURL, true)!;
            await repo.Call<Task>("ReloadAsync");
            return (repo.GetFoP("PluginMaster") as IEnumerable)?.Cast<object>().ToList();
        }
        catch (Exception e)
        {
            IceLog.Error($"[DalamudReflector] Failed to get plugin master:\n{e.Message}\n{e.StackTrace}");
            return null;
        }
    }

    /// <summary>
    /// Installs a plugin from a repo (and adds the repo if they don't have it). Returns if it actually ended up loaded or not
    /// </summary>
    public static async Task<bool> AddPlugin(string masterURL, string pluginInternalName)
    {
        var plugins = await GetPluginMaster(masterURL);
        var manifest = plugins?.FirstOrDefault(x => (string?)x.GetFoP("InternalName") == pluginInternalName);
        if (manifest == null)
        {
            IceLog.Error($"[DalamudReflector] Failed to add plugin: {pluginInternalName} not found in {masterURL}");
            return false;
        }

        try
        {
            var pm = GetPluginManager();
            if (!HasRepo(masterURL))
                AddRepo(masterURL, true);
            ReloadPluginMasters(); // otherwise it shows up as orphaned in the installer

            var install = pm.Call<Task>("InstallPluginAsync", manifest, false, PluginLoadReason.Installer);
            await install;
            if (install.GetFoP("Result") is { } localPlugin && localPlugin.GetFoP("IsLoaded") is true)
                return true;
            IceLog.Error($"[DalamudReflector] {pluginInternalName} installed but did not load");
        }
        catch (Exception e)
        {
            IceLog.Error($"[DalamudReflector] Failed to install {pluginInternalName}:\n{e.Message}\n{e.StackTrace}");
        }
        return false;
    }

    /// <summary>Reads all the repos again (same as closing + opening the plugin installer)</summary>
    public static void ReloadPluginMasters()
    {
        var mgr = GetPluginManager();
        mgr.GetType().GetMethod("SetPluginReposFromConfigAsync", BindingFlags.Instance | BindingFlags.Public)?.Invoke(mgr, [true]);
    }

    /// <summary>Tells Dalamud to save its own config (need to do this after <see cref="AddRepo"/>)</summary>
    public static void SaveDalamudConfig()
    {
        var conf = GetDalamudConfiguration();
        conf.GetType().GetMethod("QueueSave", BindingFlags.Instance | BindingFlags.Public)?.Invoke(conf, null);
    }
    #endregion

    internal static void Dispose()
    {
        Svc.Framework.Update -= MonitorPlugins;
        PluginCache.Clear();
        OnPluginsChangedActions.Clear();
        PrevInstalledPluginState = [];
        IsMonitoring = false;
    }
}
