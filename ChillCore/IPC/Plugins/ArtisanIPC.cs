using ChillCore.Reflection;
using System.Collections;
using System.Collections.Generic;

namespace ChillCore.IPC.Plugins;

public class ArtisanIPC
{
    public const string Name = "Artisan";
    public ArtisanIPC() => IceIPC.Init(this, Name, SafeWrapper.AnyException);
    public bool Installed => DalamudReflector.HasPlugin(Name);

    [IceIPC] public readonly Func<bool> IsBusy = null!;
    [IceIPC] public readonly Func<bool> GetEnduranceStatus = null!;
    [IceIPC] public readonly Action<bool> SetEnduranceStatus = null!;
    [IceIPC] public readonly Func<bool> IsListRunning = null!;
    [IceIPC] public readonly Func<bool> IsListPaused = null!;
    [IceIPC] public readonly Action<bool> SetListPause = null!;
    [IceIPC] public readonly Func<bool> GetStopRequest = null!;
    [IceIPC] public readonly Action<bool> SetStopRequest = null!;
    [IceIPC] public readonly Action<ushort, int> CraftItem = null!;

    // Everything past here is per recipe (first uint is the recipe id)
    // The bool at the end is if it's just temporary. The "BackToNormal" ones undo it, and only work on the temporary ones
    [IceIPC] public readonly Action<uint, string, bool> ChangeSolver = null!;
    [IceIPC] public readonly Action<uint> SetTempSolverBackToNormal = null!;

    [IceIPC] public readonly Action<uint, uint, bool, bool> ChangeFood = null!;
    [IceIPC] public readonly Action<uint> SetTempFoodBackToNormal = null!;

    [IceIPC] public readonly Action<uint, uint, bool, bool> ChangePotion = null!;
    [IceIPC] public readonly Action<uint> SetTempPotionBackToNormal = null!;

    [IceIPC] public readonly Action<uint, uint, bool> ChangeManual = null!;
    [IceIPC] public readonly Action<uint> SetTempManualBackToNormal = null!;

    [IceIPC] public readonly Action<uint, uint, bool> ChangeSquadronManual = null!;
    [IceIPC] public readonly Action<uint> SetTempSquadronManualBackToNormal = null!;

    [IceIPC] public readonly Action<uint, uint, bool> ChangeExpertProfileID = null!;
    [IceIPC] public readonly Action<uint> SetTempExpertProfileIDBackToNormal = null!;

    [IceIPC] public readonly Action<uint, uint, bool> ChangeExpertMaxSteadyUses = null!;
    [IceIPC] public readonly Action<uint> SetTempExpertMaxSteadyUsesBackToNormal = null!;

    [IceIPC] public readonly Action<uint, uint, bool> ChangeExpertMaxMaterialMiracleUses = null!;
    [IceIPC] public readonly Action<uint> SetTempExpertMaxMaterialMiracleUsesBackToNormal = null!;

    [IceIPC] public readonly Action<uint, uint, bool> ChangeExpertMinimumStepsBeforeMiracle = null!;
    [IceIPC] public readonly Action<uint> SetTempExpertMinimumStepsBeforeMiracleBackToNormal = null!;

    // Except for the standard ones, those are for every recipe
    [IceIPC] public readonly Action<uint, bool> ChangeStandardMaxMaterialMiracleUses = null!;
    [IceIPC] public readonly Action SetTempStandardMaxMaterialMiracleUsesBackToNormal = null!;

    [IceIPC] public readonly Action<uint, bool> ChangeStandardMinimumStepsBeforeMiracle = null!;
    [IceIPC] public readonly Action SetTempStandardMinimumStepsBeforeMiracleBackToNormal = null!;

    [IceIPC] public readonly Func<List<(string, int)>> ReturnMacroInfo = null!;

    public class MacroInfo
    {
        public string Name = string.Empty;
        public int Id;
    }

    /// <summary>
    /// All the macros they have saved in Artisan (empty if it's not there) <br></br>
    /// Grabs them straight out of Artisan's config with reflection, so don't go calling this every frame
    /// </summary>
    public List<MacroInfo> MacroList()
    {
        List<MacroInfo> macros = [];

        if (!DalamudReflector.TryGetDalamudPlugin(Name, out var artisan))
            return macros;

        if (artisan.GetFoP("Config").GetFoP("MacroSolverConfig").GetFoP("Macros") is not IList macroList)
            return macros;

        foreach (var macro in macroList)
        {
            macros.Add(new()
            {
                Name = macro.GetFoP<string>("Name") ?? string.Empty,
                Id = macro.GetFoP<int>("ID"),
            });
        }

        return macros;
    }
}
