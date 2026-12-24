using ChillCore.Logging;
using ChillCore.Services;
using Dalamud.Hooking;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace ChillCore.Hooks;

// Ported from ECommons' EzHook / EzDelegate (MIT, NightmareXIV).
//
// Wrapper around Dalamud's Hook<T>:
//  - Created lazily on Enable(), and Disable() fully disposes it (Dalamud's Disable() only pauses the detour)
//  - Use Pause() if you only want to pause
//  - Every hook still alive is disposed on ChillCoreMain.Dispose()
//  - Original works even while unhooked (falls back to calling the function directly)
//
// Ex: _hook = new IceHook<FireCallbackDelegate>("E8 ?? ?? ?? ?? 0F B6 E8 8B 44 24 20", Detour, autoEnable: false);

public class IceHook<T> where T : Delegate
{
    public nint Address { get; private set; }
    public T Detour { get; private set; }
    /// <summary>Delegate pointing straight at <see cref="Address"/>; callable without hooking.</summary>
    public T Delegate { get; private set; }

    private Hook<T>? HookDelegate;

    /// <param name="sig">Signature to scan the .text section for.</param>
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

    /// <summary>Original function. Uses the hook's trampoline while hooked, otherwise <see cref="Delegate"/>.</summary>
    public T Original => HookDelegate?.Original ?? Delegate;

    /// <summary>Creates the hook if needed and enables it.</summary>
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

    /// <summary>Stops calling the detour but keeps the hook installed.</summary>
    public void Pause()
    {
        if (HookDelegate != null && HookDelegate.IsEnabled)
        {
            Log($"Pausing hook {typeof(T).FullName} at {Address:X16}");
            HookDelegate.Disable();
        }
    }

    /// <summary>Fully removes (disposes) the hook. <see cref="Enable"/> will recreate it.</summary>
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
    /// <summary>Set false to silence per-hook debug logging.</summary>
    public static bool VerboseLogging { get; set; } = true;

    internal static void DisposeAll()
    {
        foreach (var hook in RegisteredHooks.ToArray())
            GenericHelpers.Safe(hook.Dispose);
        RegisteredHooks.Clear();
    }
}

/// <summary>Turns a signature or address into a callable delegate (no hooking).</summary>
public static class IceDelegate
{
    public static T Get<T>(string sig, int offset = 0) where T : Delegate
        => Marshal.GetDelegateForFunctionPointer<T>(Svc.SigScanner.ScanText(sig) + offset);

    public static T Get<T>(nint address) where T : Delegate
        => Marshal.GetDelegateForFunctionPointer<T>(address);
}
