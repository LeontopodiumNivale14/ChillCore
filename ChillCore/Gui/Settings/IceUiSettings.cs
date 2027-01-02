using System.Collections.Generic;

namespace ChillCore.Gui.Settings;

/// <summary>Settings for everything in <see cref="IIceUiConfig"/>, already made so you don't have to</summary>
public static class IceUiSettings
{
    public static List<SettingEntry> All(string category = "Ui Options") =>
    [
        Entry("Use Ice Theme", category, () => IceUi.Config.UseIceTheme, v => IceUi.Config.UseIceTheme = v,
            null, "Theme", "Color", "Custom"),
        Entry("Compact tabs on sidebar", category, () => IceUi.Config.Compact_Ui, v => IceUi.Config.Compact_Ui = v,
            null, "Main Window", "Compact"),
        Entry("Icon-only sidebar", category, () => IceUi.Config.Compact_Icons, v => IceUi.Config.Compact_Icons = v,
            "Tab names show up when you hover the icon.", "Main Window", "Compact", "Collapse"),
        Entry("Enable Ui animations", category, () => IceUi.Config.Animations_Enabled, v => IceUi.Config.Animations_Enabled = v,
            "Sliding sidebar highlight and tab fade-in.\nTurn off if you get motion sickness or just don't like them.", "Sliding", "Motion"),
        Entry("Slide tab content in", category, () => IceUi.Config.Animations_Slide, v => IceUi.Config.Animations_Slide = v,
            "Content also slides in when switching tabs.\nOff = fade only (gentler on the eyes).", "Ui", "Animations", "Motion"),
    ];

    /// <summary>Same settings, but as a page for <see cref="SettingsPages"/></summary>
    public static SettingsPage Page(string section = "General", string name = "Window") => new(section, name,
        new("Look",
            Toggle("Use Ice theme", () => IceUi.Config.UseIceTheme, v => IceUi.Config.UseIceTheme = v, "", "color", "custom", "ui")),
        new("Sidebar",
            Toggle("Compact tabs", () => IceUi.Config.Compact_Ui, v => IceUi.Config.Compact_Ui = v, "", "main window"),
            Toggle("Icons only", () => IceUi.Config.Compact_Icons, v => IceUi.Config.Compact_Icons = v, "Tab names show up when you hover the icon", "main window", "compact", "collapse")),
        new("Animations",
            Toggle("Animations", () => IceUi.Config.Animations_Enabled, v => IceUi.Config.Animations_Enabled = v, "Sliding sidebar highlight and tab fade-in. Turn it off if you get motion sickness, or just don't like them", "ui"),
            Toggle("Slide pages in", () => IceUi.Config.Animations_Slide, v => IceUi.Config.Animations_Slide = v, "Off = fade only, which is gentler on the eyes", "motion").Under(() => IceUi.Config.Animations_Enabled)));

    private static SettingEntry Toggle(string label, Func<bool> get, Action<bool> set, string description, params string[] keywords)
        => SettingEntry.Toggle(label, get, v => { set(v); IceUi.Save(); }, description, keywords);

    private static SettingEntry Entry(string label, string category, Func<bool> get, Action<bool> set, string? tooltip, params string[] keywords)
        => SettingEntry.Checkbox(label, category, get, v => { set(v); IceUi.Save(); }, tooltip, keywords);
}
