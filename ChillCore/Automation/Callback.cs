using ChillCore.Logging;
using FFXIVClientStructs.FFXIV.Component.GUI;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace ChillCore.Automation;

// Ported from ECommons (MIT, NightmareXIV).
// Fires a callback on an addon, same way that the game does it when you click on something
// Ex: Callback.Fire(addon, true, 13, index, leveId)

public static unsafe class Callback
{
    public static readonly AtkValue ZeroAtkValue = new() { Type = 0, Int = 0 };

    /// <summary>
    /// Fires a callback on <paramref name="Base"/> with whatever values you give it <br></br>
    /// Works with: uint, int, float, bool, string, and just a raw <see cref="AtkValue"/>
    /// </summary>
    public static void Fire(AtkUnitBase* Base, bool updateState, params object[] values)
    {
        if (Base == null) throw new Exception("Null UnitBase");
        var atkValues = (AtkValue*)Marshal.AllocHGlobal(values.Length * sizeof(AtkValue));
        if (atkValues == null) return;
        try
        {
            for (var i = 0; i < values.Length; i++)
            {
                switch (values[i])
                {
                    case uint uintValue:
                        atkValues[i].Type = AtkValueType.UInt;
                        atkValues[i].UInt = uintValue;
                        break;
                    case int intValue:
                        atkValues[i].Type = AtkValueType.Int;
                        atkValues[i].Int = intValue;
                        break;
                    case float floatValue:
                        atkValues[i].Type = AtkValueType.Float;
                        atkValues[i].Float = floatValue;
                        break;
                    case bool boolValue:
                        atkValues[i].Type = AtkValueType.Bool;
                        atkValues[i].Byte = (byte)(boolValue ? 1 : 0);
                        break;
                    case string stringValue:
                        {
                            atkValues[i].Type = AtkValueType.String;
                            var stringBytes = Encoding.UTF8.GetBytes(stringValue);
                            var stringAlloc = Marshal.AllocHGlobal(stringBytes.Length + 1);
                            Marshal.Copy(stringBytes, 0, stringAlloc, stringBytes.Length);
                            Marshal.WriteByte(stringAlloc, stringBytes.Length, 0);
                            atkValues[i].String = (byte*)stringAlloc;
                            break;
                        }
                    case AtkValue rawValue:
                        atkValues[i] = rawValue;
                        break;
                    default:
                        throw new ArgumentException($"Unable to convert type {values[i]?.GetType()} to AtkValue");
                }
            }
            IceLog.Verbose($"Firing callback: {Base->NameString}, valueCount = {values.Length}, updateState = {updateState}, values:\n{string.Join("\n", DecodeValues(values.Length, atkValues).Select(x => $"    {x}"))}");
            Base->FireCallback((uint)values.Length, atkValues, updateState);
        }
        finally
        {
            for (var i = 0; i < values.Length; i++)
            {
                if (atkValues[i].Type == AtkValueType.String)
                    Marshal.FreeHGlobal(new IntPtr(atkValues[i].String));
            }
            Marshal.FreeHGlobal(new IntPtr(atkValues));
        }
    }

    public static List<string> DecodeValues(int cnt, AtkValue* values)
    {
        var atkValueList = new List<string>();
        try
        {
            for (var i = 0; i < cnt; i++)
                atkValueList.Add(DecodeValue(values[i]));
        }
        catch (Exception e)
        {
            e.Log();
        }
        return atkValueList;
    }

    public static string DecodeValue(AtkValue a)
    {
        var str = new StringBuilder(a.Type.ToString()).Append(": ");
        switch (a.Type)
        {
            case AtkValueType.Int:
                str.Append(a.Int);
                break;
            case AtkValueType.ConstString:
            case AtkValueType.WideString:
            case AtkValueType.ManagedString:
            case AtkValueType.String:
                str.Append(Marshal.PtrToStringUTF8(new IntPtr(a.String)));
                break;
            case AtkValueType.UInt:
                str.Append(a.UInt);
                break;
            case AtkValueType.Bool:
                str.Append(a.Byte != 0);
                break;
            case AtkValueType.Float:
                str.Append(a.Float);
                break;
            default:
                str.Append($"Unknown Type: {a.Int}");
                break;
        }
        return str.ToString();
    }
}
