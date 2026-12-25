using ChillCore.Logging;
using ChillCore.Services;
using Dalamud.Plugin.Ipc;
using Dalamud.Plugin.Ipc.Exceptions;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Reflection;

namespace ChillCore.IPC;

// Ported from ECommons' EzIPC (MIT, NightmareXIV)
// Attributes have the same names just w/ Ice in them ([IceIPC]/[IceIPCEvent]), and the naming rules + how it acts are all the same
// Only real difference is the safe wrappers get built with expression trees, instead of ~750 lines of copy/paste for each amount of generics
//
// If you want to call another plugin:
//   public class NavmeshIPC
//   {
//       public NavmeshIPC() => IceIPC.Init(this, "vnavmesh", SafeWrapper.AnyException);
//       [IceIPC("Nav.%m")] public readonly Func<bool> IsReady;     // -> "vnavmesh.Nav.IsReady"
//   }
//
// If you want other plugins to call yours:
//   [IceIPC] public bool IsBusy() => ...;                            // -> "<YourInternalName>.IsBusy"
//
// Events:
//   [IceIPCEvent] public void OnSomething(int x) { }                 // listens to "<prefix>.OnSomething"
//   [IceIPCEvent] public Action<int> FireSomething;                  // calling this one sends the event out
//
// For the names: if you don't give it one, it's just the name of the member. "%m" = member name, "%p" = your plugin's internal name
// Everything gets cleaned up on ChillCoreMain.Dispose(), so don't need to worry about it

public enum SafeWrapper
{
    /// <summary>Just calls it directly. If it throws, that's on you to deal with</summary>
    None,
    /// <summary>Ignores the "IPC not ready" errors (plugin isn't loaded), and gives you the default instead</summary>
    IPCException,
    /// <summary>Ignores EVERY exception, and gives you the default instead</summary>
    AnyException,
    /// <summary>Uses whichever one you gave to <see cref="IceIPC.Init(object, string?, SafeWrapper)"/>. Only works on the attribute</summary>
    Inherit = 255,
}

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
public class IceIPCAttribute(string? ipcName = null, bool applyPrefix = true, Type? actionLastGenericType = null, SafeWrapper wrapper = SafeWrapper.Inherit) : Attribute
{
    public string? IPCName = ipcName;
    public bool ApplyPrefix = applyPrefix;
    /// <summary>Actions need something as their last generic type, so this is just filler. Defaults to object, since that's what pretty much every plugin uses</summary>
    public Type ActionLastGenericType = actionLastGenericType ?? typeof(object);
    public SafeWrapper Wrapper = wrapper;
}

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
public class IceIPCEventAttribute(string? ipcName = null, bool applyPrefix = true, Type? actionLastGenericType = null) : Attribute
{
    public string? IPCName = ipcName;
    public bool ApplyPrefix = applyPrefix;
    public Type ActionLastGenericType = actionLastGenericType ?? typeof(object);
}

/// <summary>In case you need to unregister just one IPC early. Normally you'll never need this, Dispose already takes care of it</summary>
public sealed class IceIPCDisposalToken
{
    public readonly string IpcTag;
    public readonly bool IsEvent;
    public bool IsDisposed { get; private set; }
    private readonly Action DisposeAction;

    internal IceIPCDisposalToken(string name, bool isEvent, Action disposeAction)
    {
        IpcTag = name;
        IsEvent = isEvent;
        DisposeAction = disposeAction;
    }

    public void Dispose()
    {
        if (IsDisposed) return;
        IsDisposed = true;
        try
        {
            DisposeAction();
        }
        catch (Exception e)
        {
            IceLog.Error($"[IceIPC] Error while disposing {IpcTag}");
            e.Log();
        }
    }
}

public static class IceIPC
{
    /// <summary>Goes off whenever one of the safe wrappers ignores an exception</summary>
    public static event Action<Exception>? OnSafeInvocationException;

    /// <summary>Set this to false if you don't want each one spamming the debug log</summary>
    public static bool VerboseLogging { get; set; } = true;

    private static readonly List<IceIPCDisposalToken> Unregister = [];

    private static readonly MethodInfo InvokeExceptionMethod =
        typeof(IceIPC).GetMethod(nameof(InvokeOnSafeInvocationException), BindingFlags.NonPublic | BindingFlags.Static)!;

    internal static void InvokeOnSafeInvocationException(Exception e) => OnSafeInvocationException?.Invoke(e);

    /// <summary>Registers everything on <paramref name="instance"/> that has [IceIPC]/[IceIPCEvent] on it (just the non static ones)</summary>
    /// <param name="prefix">Goes in front of the IPC name. Defaults to your plugin's internal name, so if you're calling another plugin then set it to theirs</param>
    public static IceIPCDisposalToken[] Init(object instance, string? prefix = null, SafeWrapper safeWrapper = SafeWrapper.None)
        => Init(instance, instance.GetType(), prefix, safeWrapper);

    /// <summary>Same thing, but for all the static ones on <paramref name="staticType"/></summary>
    public static IceIPCDisposalToken[] Init(Type staticType, string? prefix = null, SafeWrapper safeWrapper = SafeWrapper.None)
        => Init(null, staticType, prefix, safeWrapper);

    private static IceIPCDisposalToken[] Init(object? instance, Type type, string? prefix, SafeWrapper safeWrapper)
    {
        if (safeWrapper == SafeWrapper.Inherit)
            throw new InvalidOperationException($"{nameof(SafeWrapper.Inherit)} is only valid on the IceIPC attribute.");

        var ret = new List<IceIPCDisposalToken>();
        var flags = BindingFlags.Public | BindingFlags.NonPublic | (instance != null ? BindingFlags.Instance : BindingFlags.Static);
        prefix ??= Svc.PluginInterface.InternalName;

        foreach (var method in type.GetMethods(flags))
        {
            if (method.GetCustomAttribute<IceIPCAttribute>() is { } attr)
                Try($"provider {type.Name}.{method.Name}", () => ret.Add(RegisterProvider(instance, method, attr, prefix)));
            else if (method.GetCustomAttribute<IceIPCEventAttribute>() is { } evAttr)
                Try($"event subscriber {type.Name}.{method.Name}", () => ret.Add(SubscribeEvent(instance, method, evAttr, prefix)));
        }

        foreach (var member in GetDelegateMembers(type, flags))
        {
            if (member.Member.GetCustomAttribute<IceIPCAttribute>() is { } attr)
                Try($"subscriber {type.Name}.{member.Member.Name}", () => AssignSubscriber(instance, member, attr, prefix, attr.Wrapper == SafeWrapper.Inherit ? safeWrapper : attr.Wrapper));
            else if (member.Member.GetCustomAttribute<IceIPCEventAttribute>() is { } evAttr)
                Try($"event provider {type.Name}.{member.Member.Name}", () => AssignEventSender(instance, member, evAttr, prefix));
        }

        Unregister.AddRange(ret);
        return [.. ret];
    }

    #region Registration
    // [IceIPC] on a method: this is us giving it to other plugins
    private static IceIPCDisposalToken RegisterProvider(object? instance, MethodInfo method, IceIPCAttribute attr, string prefix)
    {
        var name = BuildName(attr.IPCName, method.Name, attr.ApplyPrefix, prefix);
        var isAction = method.ReturnType == typeof(void);
        Type[] generics = [.. method.GetParameters().Select(x => x.ParameterType), isAction ? attr.ActionLastGenericType : method.ReturnType];

        var provider = GetGate("GetIpcProvider", generics, name, out var providerType);
        var register = providerType.GetMethod(isAction ? "RegisterAction" : "RegisterFunc")!;
        var del = BindMethod(register.GetParameters()[0].ParameterType, instance, method);
        register.Invoke(provider, [del]);
        Log($"Registered provider {name} -> {method.DeclaringType?.Name}.{method.Name}");

        var unregister = providerType.GetMethod(isAction ? "UnregisterAction" : "UnregisterFunc")!;
        return new IceIPCDisposalToken(name, false, () => unregister.Invoke(provider, []));
    }

    // [IceIPCEvent] on a method: listening for someone's event
    private static IceIPCDisposalToken SubscribeEvent(object? instance, MethodInfo method, IceIPCEventAttribute attr, string prefix)
    {
        if (method.ReturnType != typeof(void))
            throw new InvalidOperationException("Event method must return void");
        var name = BuildName(attr.IPCName, method.Name, attr.ApplyPrefix, prefix);
        Type[] generics = [.. method.GetParameters().Select(x => x.ParameterType), attr.ActionLastGenericType];

        var subscriber = GetGate("GetIpcSubscriber", generics, name, out var subscriberType);
        var subscribe = subscriberType.GetMethod("Subscribe")!;
        var del = BindMethod(subscribe.GetParameters()[0].ParameterType, instance, method);
        subscribe.Invoke(subscriber, [del]);
        Log($"Subscribed {method.DeclaringType?.Name}.{method.Name} to event {name}");

        var unsubscribe = subscriberType.GetMethod("Unsubscribe")!;
        return new IceIPCDisposalToken(name, true, () => unsubscribe.Invoke(subscriber, [del]));
    }

    // [IceIPC] on a Func/Action field: this is us calling another plugin
    private static void AssignSubscriber(object? instance, DelegateMember member, IceIPCAttribute attr, string prefix, SafeWrapper wrapper)
    {
        var name = BuildName(attr.IPCName, member.Member.Name, attr.ApplyPrefix, prefix);
        var invoke = member.Invoke;
        var isAction = invoke.ReturnType == typeof(void);
        var paramTypes = invoke.GetParameters().Select(x => x.ParameterType).ToArray();
        Type[] generics = [.. paramTypes, isAction ? attr.ActionLastGenericType : invoke.ReturnType];

        var subscriber = GetGate("GetIpcSubscriber", generics, name, out var subscriberType);
        var callMethod = subscriberType.GetMethod(isAction ? "InvokeAction" : "InvokeFunc")!;

        var parameters = paramTypes.Select(Expression.Parameter).ToArray();
        Expression body = Expression.Call(Expression.Constant(subscriber, subscriberType), callMethod, parameters);

        if (wrapper != SafeWrapper.None)
        {
            var retType = invoke.ReturnType;
            // If there's nothing on the other end then no point in calling it
            var hasHandler = Expression.Property(Expression.Constant(subscriber, typeof(ICallGateSubscriber)), isAction ? "HasAction" : "HasFunction");
            body = Expression.Condition(hasHandler, body, Expression.Default(retType), retType);

            var exType = wrapper == SafeWrapper.IPCException ? typeof(IpcNotReadyError) : typeof(Exception);
            var ex = Expression.Parameter(exType, "e");
            var onError = Expression.Block(retType, Expression.Call(InvokeExceptionMethod, ex), Expression.Default(retType));
            body = Expression.TryCatch(body, Expression.Catch(ex, onError));
        }

        member.SetValue(instance, Expression.Lambda(member.DelegateType, body, parameters).Compile());
        Log($"Assigned subscriber {name} -> {member.Member.DeclaringType?.Name}.{member.Member.Name} (wrapper: {wrapper})");
    }

    // [IceIPCEvent] on an Action field: calling it sends the event out to whoever is listening
    private static void AssignEventSender(object? instance, DelegateMember member, IceIPCEventAttribute attr, string prefix)
    {
        if (member.Invoke.ReturnType != typeof(void))
            throw new InvalidOperationException("Only void-returning delegates may be registered as events");
        var name = BuildName(attr.IPCName, member.Member.Name, attr.ApplyPrefix, prefix);
        var paramTypes = member.Invoke.GetParameters().Select(x => x.ParameterType).ToArray();
        Type[] generics = [.. paramTypes, attr.ActionLastGenericType];

        var provider = GetGate("GetIpcProvider", generics, name, out var providerType);
        var send = providerType.GetMethod("SendMessage")!;
        var parameters = paramTypes.Select(Expression.Parameter).ToArray();
        var body = Expression.Call(Expression.Constant(provider, providerType), send, parameters);

        member.SetValue(instance, Expression.Lambda(member.DelegateType, body, parameters).Compile());
        Log($"Assigned event sender {name} -> {member.Member.DeclaringType?.Name}.{member.Member.Name}");
    }
    #endregion

    #region Helpers
    private static Delegate BindMethod(Type delegateType, object? instance, MethodInfo method)
        => method.IsStatic ? Delegate.CreateDelegate(delegateType, method) : Delegate.CreateDelegate(delegateType, instance, method);

    private static string BuildName(string? ipcName, string memberName, bool applyPrefix, string prefix)
    {
        var name = (ipcName ?? memberName)
            .Replace("%m", memberName)
            .Replace("%p", Svc.PluginInterface.InternalName);
        return applyPrefix ? $"{prefix}.{name}" : name;
    }

    /// <summary>Calls GetIpcProvider/GetIpcSubscriber from IDalamudPluginInterface with the right amount of generics</summary>
    private static object GetGate(string methodName, Type[] generics, string name, out Type gateType)
    {
        var method = typeof(IDalamudPluginInterface).GetMethods()
            .FirstOrDefault(m => m.Name == methodName && m.IsGenericMethodDefinition && m.GetGenericArguments().Length == generics.Length
                && m.GetParameters() is [{ ParameterType: var p }] && p == typeof(string))
            ?? throw new InvalidOperationException($"{methodName} with {generics.Length} generic arguments not found (max is 9 total).");
        var generic = method.MakeGenericMethod(generics);
        gateType = generic.ReturnType;
        return generic.Invoke(Svc.PluginInterface, [name])!;
    }

    private sealed record DelegateMember(MemberInfo Member, Type DelegateType, MethodInfo Invoke, Action<object?, object?> SetValue);

    /// <summary>All the fields and properties that are delegates (get-only ones too, those go through their backing field)</summary>
    private static IEnumerable<DelegateMember> GetDelegateMembers(Type type, BindingFlags flags)
    {
        foreach (var f in type.GetFields(flags))
        {
            if (f.Name.EndsWith(">k__BackingField")) continue;
            if (typeof(Delegate).IsAssignableFrom(f.FieldType))
                yield return new(f, f.FieldType, f.FieldType.GetMethod("Invoke")!, f.SetValue);
        }
        foreach (var p in type.GetProperties(flags))
        {
            if (!typeof(Delegate).IsAssignableFrom(p.PropertyType)) continue;
            Action<object?, object?>? setter = p.SetMethod != null
                ? p.SetValue
                : type.GetField($"<{p.Name}>k__BackingField", flags) is { } backing ? backing.SetValue : null;
            if (setter == null)
            {
                if (p.GetCustomAttribute<IceIPCAttribute>() != null || p.GetCustomAttribute<IceIPCEventAttribute>() != null)
                    IceLog.Warning($"[IceIPC] {type.Name}.{p.Name} has no setter, skipping");
                continue;
            }
            yield return new(p, p.PropertyType, p.PropertyType.GetMethod("Invoke")!, setter);
        }
    }

    private static void Try(string what, Action action)
    {
        try
        {
            action();
        }
        catch (Exception e)
        {
            IceLog.Error($"[IceIPC] Failed to initialize {what}");
            e.Log();
        }
    }

    private static void Log(string s)
    {
        if (VerboseLogging) IceLog.Debug($"[IceIPC] {s}");
    }
    #endregion

    internal static void Dispose()
    {
        foreach (var token in Unregister)
            token.Dispose();
        Unregister.Clear();
        OnSafeInvocationException = null;
    }
}
