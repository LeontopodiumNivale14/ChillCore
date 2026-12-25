using System.Reflection;

namespace ChillCore.Reflection;

// Minimal subset of ECommons' ReflectionHelper (MIT, NightmareXIV): read/write/call private members by name.

public static class ReflectionHelper
{
    public const BindingFlags AllFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    /// <summary>Gets a field or property (checks the base types too). Null if it can't find it</summary>
    public static object? GetFoP(this object? obj, string name)
    {
        if (obj == null) return null;
        for (var type = obj.GetType(); type != null; type = type.BaseType)
        {
            if (type.GetField(name, AllFlags | BindingFlags.DeclaredOnly) is { } f) return f.GetValue(obj);
            if (type.GetProperty(name, AllFlags | BindingFlags.DeclaredOnly) is { } p) return p.GetValue(obj);
        }
        return null;
    }

    public static T? GetFoP<T>(this object? obj, string name) => (T?)GetFoP(obj, name);

    /// <summary>Sets a field or property (checks the base types too). Throws if it can't find it</summary>
    public static void SetFoP(this object obj, string name, object? value)
    {
        for (var type = obj.GetType(); type != null; type = type.BaseType)
        {
            if (type.GetField(name, AllFlags | BindingFlags.DeclaredOnly) is { } f) { f.SetValue(obj, value); return; }
            if (type.GetProperty(name, AllFlags | BindingFlags.DeclaredOnly) is { } p) { p.SetValue(obj, value); return; }
        }
        throw new MissingMemberException(obj.GetType().FullName, name);
    }

    /// <summary>
    /// Calls a method by its name. Uses the first one that can take <paramref name="args"/>, <br></br>
    /// and if there's any optional ones left at the end it just fills in the defaults
    /// </summary>
    public static object? Call(this object obj, string name, params object?[] args)
    {
        foreach (var m in obj.GetType().GetMethods(AllFlags))
        {
            if (m.Name != name || m.IsGenericMethodDefinition) continue;
            var ps = m.GetParameters();
            if (ps.Length < args.Length || ps.Skip(args.Length).Any(p => !p.HasDefaultValue)) continue;
            var matches = true;
            for (var i = 0; i < args.Length && matches; i++)
                matches = args[i] == null ? !ps[i].ParameterType.IsValueType : ps[i].ParameterType.IsInstanceOfType(args[i]);
            if (!matches) continue;
            var full = args.Concat(ps.Skip(args.Length).Select(p => p.DefaultValue)).ToArray();
            return m.Invoke(obj, full);
        }
        throw new MissingMethodException(obj.GetType().FullName, name);
    }

    public static T Call<T>(this object obj, string name, params object?[] args) => (T)Call(obj, name, args)!;
}
