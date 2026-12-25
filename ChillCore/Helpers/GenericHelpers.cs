using ChillCore.Gui;
using ChillCore.Logging;
using ChillCore.Services;
using FFXIVClientStructs.FFXIV.Component.GUI;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace ChillCore;

// Ported subset of ECommons' GenericHelpers (MIT, NightmareXIV).
// Keeping this in the main namespace, that way you can just do `global using static ChillCore.GenericHelpers;`

public static unsafe partial class GenericHelpers
{
    #region Safe
    /// <summary>Runs something in a try/catch, and logs it if it breaks (unless you tell it not to)</summary>
    public static void Safe(Action action, bool suppressErrors = false)
    {
        try
        {
            action();
        }
        catch (Exception e)
        {
            if (!suppressErrors) IceLog.Error($"{e.Message}\n{e.StackTrace ?? ""}");
        }
    }

    /// <inheritdoc cref="Safe(Action, bool)"/>
    public static void Safe(Action action, Action<string> fail, bool suppressErrors = false)
    {
        try
        {
            action();
        }
        catch (Exception e)
        {
            try
            {
                fail(e.Message);
            }
            catch (Exception ex)
            {
                IceLog.Error($"Error while trying to process error handler:\n{ex.Message}\n{ex.StackTrace ?? ""}");
                suppressErrors = false;
            }
            if (!suppressErrors) IceLog.Error($"{e.Message}\n{e.StackTrace ?? ""}");
        }
    }
    #endregion

    #region Addons

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsAddonReady(AtkUnitBase* addon)
        => addon != null && addon->IsVisible && addon->UldManager.LoadedState == AtkLoadState.Loaded && addon->IsFullyLoaded();

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsAddonReady(AtkComponentNode* addon)
        => addon != null && addon->AtkResNode.IsVisible() && addon->Component->UldManager.LoadedState == AtkLoadState.Loaded;

    public static bool IsReady(this ref AtkUnitBase addon)
        => addon.IsVisible && addon.UldManager.LoadedState == AtkLoadState.Loaded && addon.IsFullyLoaded();

    /// <summary>Gets the first addon it finds with that name</summary>
    public static bool TryGetAddonByName<T>(string addon, out T* addonPtr) where T : unmanaged
    {
        var a = Svc.GameGui.GetAddonByName(addon, 1);
        if (a.IsNull)
        {
            addonPtr = null;
            return false;
        }
        addonPtr = (T*)a.Address;
        return true;
    }

    /// <summary>True if the screen isn't faded out/loading</summary>
    public static bool IsScreenReady()
    {
        { if (TryGetAddonByName<AtkUnitBase>("NowLoading", out var addon) && addon->IsVisible) return false; }
        { if (TryGetAddonByName<AtkUnitBase>("FadeMiddle", out var addon) && addon->IsVisible) return false; }
        { if (TryGetAddonByName<AtkUnitBase>("FadeBack", out var addon) && addon->IsVisible) return false; }
        return true;
    }

    #endregion

    #region Conditions
    /// <summary>All the usual "you're busy" conditions that stop you from interacting with things</summary>
    public static bool IsOccupied()
    {
        var c = Svc.Condition;
        return c[ConditionFlag.Occupied]
            || c[ConditionFlag.Occupied30]
            || c[ConditionFlag.Occupied33]
            || c[ConditionFlag.Occupied38]
            || c[ConditionFlag.Occupied39]
            || c[ConditionFlag.OccupiedInCutSceneEvent]
            || c[ConditionFlag.OccupiedInEvent]
            || c[ConditionFlag.OccupiedInQuestEvent]
            || c[ConditionFlag.OccupiedSummoningBell]
            || c[ConditionFlag.WatchingCutscene]
            || c[ConditionFlag.WatchingCutscene78]
            || c[ConditionFlag.BetweenAreas]
            || c[ConditionFlag.BetweenAreas51]
            || c[ConditionFlag.InThatPosition]
            || c[ConditionFlag.Crafting]
            || c[ConditionFlag.ExecutingCraftingAction]
            || c[ConditionFlag.PreparingToCraft]
            || c[ConditionFlag.Unconscious]
            || c[ConditionFlag.MeldingMateria]
            || c[ConditionFlag.Gathering]
            || c[ConditionFlag.OperatingSiegeMachine]
            || c[ConditionFlag.CarryingItem]
            || c[ConditionFlag.CarryingObject]
            || c[ConditionFlag.BeingMoved]
            || c[ConditionFlag.RidingPillion]
            || c[ConditionFlag.Mounting]
            || c[ConditionFlag.Mounting71]
            || c[ConditionFlag.ParticipatingInCustomMatch]
            || c[ConditionFlag.PlayingLordOfVerminion]
            || c[ConditionFlag.ChocoboRacing]
            || c[ConditionFlag.PlayingMiniGame]
            || c[ConditionFlag.Performing]
            || c[ConditionFlag.PreparingToCraft]
            || c[ConditionFlag.Fishing]
            || c[ConditionFlag.Transformed]
            || c[ConditionFlag.UsingHousingFunctions]
            || Svc.Objects.LocalPlayer?.IsTargetable != true;
    }
    #endregion

    #region Misc
    public static bool EqualsAny<T>(this T obj, params T[] values) => values.Any(x => Equals(x, obj));
    public static bool EqualsAny<T>(this T obj, IEnumerable<T> values) => values.Any(x => Equals(x, obj));

    public static bool IsNullOrEmpty(this string? s) => string.IsNullOrEmpty(s);

    /// <summary>Opens a url or a file, same as if you opened it from windows (ex: a link opens in your browser)</summary>
    public static void ShellStart(string s)
    {
        Safe(() => Process.Start(new ProcessStartInfo { FileName = s, UseShellExecute = true }),
             e => Notify.Error($"Could not open {s}\n{e}"));
    }
    #endregion
}
