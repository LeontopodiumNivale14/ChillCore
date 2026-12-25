using ChillCore.Configuration;

namespace ChillCore.Gui;

/// <summary>
/// All the ui options that ChillCore uses. Just need to throw this on your config class: <c>public partial class Config : IIceUiConfig</c> <br></br>
/// The names are the same as what ChilledLeves / Gather &amp; Chill already save, so nobody is losing their current settings
/// </summary>
public interface IIceUiConfig
{
    /// <summary>My colors. If it's off, it just uses whatever Dalamud style the person has (with gold accents)</summary>
    bool UseIceTheme { get; set; }
    /// <summary>Makes the sidebar rows / icons a bit tighter</summary>
    bool Compact_Ui { get; set; }
    /// <summary>Sidebar is JUST the icons</summary>
    bool Compact_Icons { get; set; }
    /// <summary>The sliding highlight on the sidebar + the fade in when you swap tabs</summary>
    bool Animations_Enabled { get; set; }
    /// <summary>Makes the tab slide in as well. Doesn't do anything if <see cref="Animations_Enabled"/> is off</summary>
    bool Animations_Slide { get; set; }
}

/// <summary>Defaults. Used up until <see cref="IceUi.Init"/> is called (or if a plugin just doesn't care to save any of this)</summary>
public class IceUiConfig : IIceUiConfig
{
    public bool UseIceTheme { get; set; } = true;
    public bool Compact_Ui { get; set; } = false;
    public bool Compact_Icons { get; set; } = false;
    public bool Animations_Enabled { get; set; } = true;
    public bool Animations_Slide { get; set; } = true;
}

/// <summary>
/// Where all the ChillCore widgets/windows get their options from <br></br>
/// Just need to call <c>IceUi.Init(C)</c> once, right after you load your config
/// </summary>
public static class IceUi
{
    private static Action? _save;

    public static IIceUiConfig Config { get; private set; } = new IceUiConfig();

    /// <param name="config">Usually just your plugin's config</param>
    /// <param name="save">How it gets saved. Defaults to <see cref="IceConfig.SaveDebounced"/>, but if you're still on EzConfig then give it C.SaveDebounced</param>
    public static void Init(IIceUiConfig config, Action? save = null)
    {
        Config = config;
        _save = save;
    }

    /// <summary>ChillCore calls this on its own whenever one of its options gets changed</summary>
    public static void Save()
    {
        if (_save != null)
            _save();
        else
            IceConfig.SaveDebounced();
    }

    internal static void Dispose()
    {
        _save = null;
        Config = new IceUiConfig();
    }
}
