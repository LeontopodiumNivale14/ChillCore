using ChillCore.Logging;
using ChillCore.Services;
using Dalamud.Hooking;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace ChillCore.Hooks;

// Ported from ECommons' EzHook / EzDelegate (MIT, NightmareXIV).
//
// Makes using Dalamud's Hook<T> a bit easier:
//  - Doesn't make the hook until you call Enable(), and Disable() gets rid of it completely (Dalamud's Disable() just pauses it)
//  - If you only want to pause it, use Pause()
//  - Any hooks that are still around get cleaned up on ChillCoreMain.Dispose()
//  - Original still works even if it's not hooked (just calls the function directly)
//
// Ex: _hook = new IceHook<FireCallbackDelegate>("E8 ?? ?? ?? ?? 0F B6 E8 8B 44 24 20", Detour, autoEnable: false);

public class IceHook<T> where T : Delegate
{
    public nint Address { get; private set; }
    public T Detour { get; private set; }
    /// <summary>Goes straight to the function at <see cref="Address"/>. You can call this without hooking it</summary>
    public T Delegate { get; private set; }

    private Hook<T>? HookDelegate;

    /// <param name="sig">Signature to look for in the .text section</param>
    public IceHook(string sig, T detour, bool autoEnable = true, int offset = 0)
        : this(Svc.SigScanner.ScanText(sig) + offset, detour, autoEnable) { }

    public IceHook(nint address, T detour, bool autoEnable = true)
    {
        Address = address;
        Delegate = Marshal.GetDelegateForFunctionPointer<T>(address);
        Detour = detour;
        Log($"Configured {typeof(T).FullName} at {address:X16}");
        if (autoEnable) Enable();
    }

    public bool IsEnabled => HookDelegate != null && HookDelegate.IsEnabled;
    public bool IsCreated => HookDelegate != null;

    /// <summary>The original function. Goes through the hook if it's hooked, otherwise just uses <see cref="Delegate"/></summary>
    public T Original => HookDelegate?.Original ?? Delegate;

    /// <summary>Makes the hook (if there isn't one yet) and turns it on</summary>
    public void Enable()
    {
        if (HookDelegate == null)
        {
            Log($"Creating hook {typeof(T).FullName} at {Address:X16}");
            HookDelegate = Svc.Hook.HookFromAddress(Address, Detour);
            HookDelegate.Enable();
            IceHookCommon.RegisteredHooks.Add(HookDelegate);
        }
        else if (!HookDelegate.IsEnabled)
        {
            Log($"Enabling hook {typeof(T).FullName} at {Address:X16}");
            HookDelegate.Enable();
        }
    }

    /// <summary>Stops calling your detour, but the hook is still there</summary>
    public void Pause()
    {
        if (HookDelegate != null && HookDelegate.IsEnabled)
        {
            Log($"Pausing hook {typeof(T).FullName} at {Address:X16}");
            HookDelegate.Disable();
        }
    }

    /// <summary>Gets rid of the hook completely. <see cref="Enable"/> just makes a new one if you need it again</summary>
    public void Disable()
    {
        if (HookDelegate == null) return;
        Log($"Disposing hook {typeof(T).FullName} at {Address:X16}");
        HookDelegate.Dispose();
        IceHookCommon.RegisteredHooks.Remove(HookDelegate);
        HookDelegate = null;
    }

    private static void Log(string s)
    {
        if (IceHookCommon.VerboseLogging) IceLog.Debug($"[IceHook] {s}");
    }
}

public static class IceHookCommon
{
    internal static readonly List<IDalamudHook> RegisteredHooks = [];
    /// <summary>Set this to false if you don't want each hook spamming the debug log</summary>
    public static bool VerboseLogging { get; set; } = true;

    internal static void DisposeAll()
    {
        foreach (var hook in RegisteredHooks.ToArray())
            GenericHelpers.Safe(hook.Dispose);
        RegisteredHooks.Clear();
    }
}

/// <summary>Takes a signature or an address and gives you something you can call (doesn't hook anything)</summary>
public static class IceDelegate
{
    public static T Get<T>(string sig, int offset = 0) where T : Delegate
        => Marshal.GetDelegateForFunctionPointer<T>(Svc.SigScanner.ScanText(sig) + offset);

    public static T Get<T>(nint address) where T : Delegate
        => Marshal.GetDelegateForFunctionPointer<T>(address);
}
