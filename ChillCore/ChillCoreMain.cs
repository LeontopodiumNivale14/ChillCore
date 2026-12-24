using ChillCore.Automation;
using ChillCore.Commands;
using ChillCore.Configuration;
using ChillCore.Gui;
using ChillCore.Hooks;
using ChillCore.IPC;
using ChillCore.Reflection;
using ChillCore.Services;

namespace ChillCore;

/// <summary>
/// Entry point for ChillCore. Call <see cref="Init"/> first thing in your plugin's constructor
/// and <see cref="Dispose"/> at the end of your plugin's Dispose().
/// </summary>
public static class ChillCoreMain
{
    public static void Init(IDalamudPluginInterface pluginInterface)
    {
        Svc.Init(pluginInterface);
    }

    /// <summary>
    /// Cleans up everything ChillCore registered on your behalf:
    /// task managers, IPC, hooks, shared data, commands, cached icons, plugin monitoring.
    /// </summary>
    public static void Dispose()
    {
        // Stop anything that might still run on the next tick first.
        GenericHelpers.Safe(TaskManager.DisposeAll);
        GenericHelpers.Safe(IceIPC.Dispose);
        GenericHelpers.Safe(IceHookCommon.DisposeAll);
        GenericHelpers.Safe(IceSharedData.Dispose);
        GenericHelpers.Safe(IceCmd.RemoveAll);
        GenericHelpers.Safe(DalamudReflector.Dispose);
        GenericHelpers.Safe(IceConfig.Dispose);
        GenericHelpers.Safe(GameIcons.ClearAll);
    }
}
