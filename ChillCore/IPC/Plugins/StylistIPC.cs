using ChillCore.Reflection;

namespace ChillCore.IPC.Plugins;

// The bool?s are the same for both of the update ones:
//  - moveItemsFromInventory: null just uses whatever they have set in Stylist
//  - shouldEquip: true ALWAYS equips it, false never does, null goes by what they have set
public class StylistIPC
{
    public const string Name = "Stylist";
    public StylistIPC() => IceIPC.Init(this, Name, SafeWrapper.AnyException);
    public bool Installed => DalamudReflector.HasPlugin(Name);

    /// <summary>Updates the gearset if there's anything to update (gearsetIndex, moveItemsFromInventory, shouldEquip)</summary>
    [IceIPC] public readonly Action<int, bool?, bool?> UpdateGearsetIfNeededEx = null!;

    /// <summary>Same thing, but for the one you have on right now (moveItemsFromInventory, shouldEquip)</summary>
    [IceIPC] public readonly Action<bool?, bool?> UpdateCurrentGearsetEx = null!;

    /// <summary>True while Stylist is still working on it</summary>
    [IceIPC] public readonly Func<bool> IsBusy = null!;
}
