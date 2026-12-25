using ChillCore.Automation;
using ChillCore.Services;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.Text.SeStringHandling;
using FFXIVClientStructs.FFXIV.Client.System.String;
using FFXIVClientStructs.FFXIV.Component.GUI;
using System.Collections.Generic;

namespace ChillCore;

// More of ECommons' GenericHelpers (MIT, NightmareXIV), needed by AddonMaster / drag-drop / tasks.

public static unsafe partial class GenericHelpers
{
    #region AddonMaster
    /// <summary>Finds an addon by its name and gives you the AddonMaster for it. A bit slower than <see cref="TryGetAddonByName{T}"/></summary>
    public static bool TryGetAddonMaster<T>(string addon, out T addonMaster) where T : IAddonMasterBase
    {
        if (TryGetAddonByName<AtkUnitBase>(addon, out var ptr))
        {
            addonMaster = (T)Activator.CreateInstance(typeof(T), (nint)ptr)!;
            return true;
        }
        addonMaster = default!;
        return false;
    }

    /// <summary>Same as above, but it uses the name of the AddonMaster's class as the addon name (SelectYesno -> "SelectYesno")</summary>
    public static bool TryGetAddonMaster<T>(out T addonMaster) where T : IAddonMasterBase
        => TryGetAddonMaster(typeof(T).Name, out addonMaster);
    #endregion

    #region Nodes / Strings
    public static AtkResNode* GetRootNode(AtkResNode* node)
    {
        var parent = node->ParentNode;
        return parent == null ? node : GetRootNode(parent);
    }

    public static SeString ReadSeString(Utf8String* utf8String)
        => utf8String != null ? SeString.Parse(utf8String->AsSpan()) : string.Empty;
    #endregion

    #region Objects
    public static bool IsTarget(this IGameObject obj)
        => Svc.Targets.Target != null && obj != null && Svc.Targets.Target.Address == obj.Address;
    #endregion

    #region Collections
    /// <summary>Finds the first item that matches <paramref name="sourceItemSelector"/>, and moves it to <paramref name="targetedIndex"/></summary>
    public static void MoveItemToPosition<T>(IList<T> list, Func<T, bool> sourceItemSelector, int targetedIndex)
    {
        var sourceIndex = -1;
        for (var i = 0; i < list.Count; i++)
        {
            if (sourceItemSelector(list[i]))
            {
                sourceIndex = i;
                break;
            }
        }
        if (sourceIndex == -1 || sourceIndex == targetedIndex)
            return;

        var item = list[sourceIndex];
        list.RemoveAt(sourceIndex);
        list.Insert(targetedIndex, item);
    }
    #endregion
}
