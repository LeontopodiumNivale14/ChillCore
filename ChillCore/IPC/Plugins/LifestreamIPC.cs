using ChillCore.Reflection;

namespace ChillCore.IPC.Plugins;

/// <summary>Mostly for getting home/to your FC/to your apartment. If you're trying to get anywhere else, use <see cref="MappingTheRealmIPC"/></summary>
public class LifestreamIPC
{
    public const string Name = "Lifestream";
    public const string Repo = "https://github.com/NightmareXIV/MyDalamudPlugins/raw/main/pluginmaster.json";
    public LifestreamIPC() => IceIPC.Init(this, Name, SafeWrapper.AnyException);
    public bool Installed => DalamudReflector.HasPlugin(Name);

    [IceIPC] public readonly Func<string, bool> AethernetTeleport = null!;
    [IceIPC] public readonly Func<uint, byte, bool> Teleport = null!;
    [IceIPC] public readonly Func<bool> TeleportToHome = null!;
    [IceIPC] public readonly Func<bool> TeleportToFC = null!;
    [IceIPC] public readonly Func<bool> TeleportToApartment = null!;
    [IceIPC] public readonly Func<bool> IsBusy = null!;
    [IceIPC] public readonly Action<string> ExecuteCommand = null!;
}
