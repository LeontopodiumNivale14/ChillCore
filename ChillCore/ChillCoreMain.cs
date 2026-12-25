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
/// Where everything starts. Call <see cref="Init"/> first thing in your plugin's constructor, <br></br>
/// and then <see cref="Dispose"/> at the end of your plugin's Dispose()
/// </summary>
public static class ChillCoreMain
{
    public static void Init(IDalamudPluginInterface pluginInterface)
    {
        Svc.Init(pluginInterface);
    }

    /// <summary>
    /// Cleans up everything that ChillCore was handling for you: <br></br>
    /// task managers, IPC, hooks, shared data, commands, saving, icons, and keeping an eye on the plugin list
    /// </summary>
    public static void Dispose()
    {
        // Need to stop these first, since they could still try to run on the next tick
        GenericHelpers.Safe(TaskManager.DisposeAll);
        GenericHelpers.Safe(IceIPC.Dispose);
        GenericHelpers.Safe(IceHookCommon.DisposeAll);
        GenericHelpers.Safe(IceSharedData.Dispose);
        GenericHelpers.Safe(IceCmd.RemoveAll);
        GenericHelpers.Safe(DalamudReflector.Dispose);
        GenericHelpers.Safe(IceConfig.Dispose); // in case a save was still waiting to go through
        GenericHelpers.Safe(IceUi.Dispose);
        GenericHelpers.Safe(GameIcons.ClearAll);
    }
}
