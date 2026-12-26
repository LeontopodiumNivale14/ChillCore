using ChillCore.Reflection;

namespace ChillCore.IPC.Plugins;

/// <summary>
/// First string is always the feature's name, second one is the config's name (if it wants one) <br></br>
/// The Get ones give you null if there's no feature/config by that name, or if Pandora isn't there
/// </summary>
public class PandoraIPC
{
    public const string Name = "PandorasBox";
    public const string Repo = "https://love.puni.sh/ment.json";

    public PandoraIPC() => IceIPC.Init(this, Name, SafeWrapper.AnyException);
    public bool Installed => DalamudReflector.HasPlugin(Name);

    [IceIPC] public readonly Func<string, bool?> GetFeatureEnabled = null!;
    [IceIPC] public readonly Func<string, string, bool?> GetConfigEnabled = null!;
    [IceIPC] public readonly Action<string, bool?> SetFeatureEnabled = null!;
    [IceIPC] public readonly Action<string, string, bool> SetConfigEnabled = null!;
    /// <summary>Turns it off for a bit (in ms), and then it turns itself back on</summary>
    [IceIPC] public readonly Action<string, int> PauseFeature = null!;
}
