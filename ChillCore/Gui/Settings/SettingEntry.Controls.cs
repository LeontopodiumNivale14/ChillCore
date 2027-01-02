using Dalamud.Interface.Utility;
using System.Collections.Generic;

namespace ChillCore.Gui.Settings;

// All the normal kinds of settings, that way you don't need to write the ImGui part for each one
// For every "set": make sure it also saves your config
public sealed partial class SettingEntry
{
    private const float DefaultWidth = 150f;

    private readonly List<Func<bool>> _needs = [];
    private Func<bool>? _shownIf;

    internal Func<bool>? Front { get; private set; }
    internal bool Indented { get; private set; }
    internal bool Enabled => _needs.TrueForAll(x => x());
    internal bool Visible => _shownIf?.Invoke() ?? true;
    internal float RowHeight; // From the last frame, since the highlight needs to go behind everything else

    /// <summary>Puts it below the setting before it, and greys it out while that one is off</summary>
    public SettingEntry Under(Func<bool> isOn)
    {
        Indented = true;
        return Needs(isOn);
    }

    /// <summary>Greyed out unless this is true</summary>
    public SettingEntry Needs(Func<bool> isOn)
    {
        _needs.Add(isOn);
        return this;
    }

    /// <summary>Completely hidden (from the search too) unless this is true</summary>
    public SettingEntry ShownIf(Func<bool> isShown)
    {
        _shownIf = isShown;
        return this;
    }

    /// <summary>Something that goes in front of it on the same line, like a checkbox to turn the whole row on. This never gets greyed out. Return false if you didn't draw anything</summary>
    public SettingEntry InFront(Func<bool> draw)
    {
        Front = draw;
        return this;
    }

    /// <summary>Anything that isn't one of the normal ones. <paramref name="label"/> is only for the search here, so you need to draw it yourself</summary>
    public static SettingEntry Custom(string label, Action draw, string description = "", params string[] keywords)
        => new() { Label = label, Draw = draw, Description = description, Keywords = keywords };

    /// <summary>Same as <see cref="Custom"/>, but it puts the label in front of it for you</summary>
    public static SettingEntry Labeled(string label, Action draw, string description = "", params string[] keywords)
        => Custom(label, () => { LabelFor(label, DefaultWidth); draw(); }, description, keywords);

    public static SettingEntry Toggle(string label, Func<bool> get, Action<bool> set, string description = "", params string[] keywords)
        => Custom(label, () =>
        {
            var value = get();
            if (ImGui.Checkbox(label, ref value))
                set(value);
        }, description, keywords);

    public static SettingEntry SliderInt(string label, Func<int> get, Action<int> set, int min, int max, string format = "%d", string description = "", params string[] keywords)
        => Labeled(label, () =>
        {
            var value = get();
            if (ImGui.SliderInt("##value", ref value, min, max, format))
                set(Math.Clamp(value, min, max)); // Ctrl + click lets you type in whatever you want
        }, description, keywords);

    public static SettingEntry SliderFloat(string label, Func<float> get, Action<float> set, float min, float max, string format = "%.1f", string description = "", params string[] keywords)
        => Labeled(label, () =>
        {
            var value = get();
            if (ImGui.SliderFloat("##value", ref value, min, max, format))
                set(Math.Clamp(value, min, max));
        }, description, keywords);

    public static SettingEntry InputInt(string label, Func<int> get, Action<int> set, int step = 1, int fastStep = 10, string description = "", params string[] keywords)
        => Labeled(label, () =>
        {
            var value = get();
            if (ImGui.InputInt("##value", ref value, step, fastStep))
                set(value);
        }, description, keywords);

    public static SettingEntry Combo(string label, Func<int> get, Action<int> set, string[] options, string description = "", params string[] keywords)
        => Labeled(label, () =>
        {
            var value = get();
            if (ImGui.Combo("##value", ref value, options, options.Length))
                set(value);
        }, description, keywords);

    public static SettingEntry Button(string label, string button, Action click, string description = "", params string[] keywords)
        => Labeled(label, () =>
        {
            if (ImGui.Button(button))
                click();
        }, description, keywords);

    // Where the settings have to end on the page (on screen). 0 = it's not being drawn on one
    internal static float ControlsEnd;

    /// <summary>Label on the left, and then whatever you draw next gets pushed to the right so that they all line up</summary>
    /// <param name="width">How wide the next thing is going to be (unscaled)</param>
    public static void LabelFor(string label, float width)
    {
        var start = ImGui.GetCursorScreenPos().X;
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted(label);
        PushRight(start, width);
    }

    /// <summary>A checkbox with its amount on the same line. You can change the amount while it's off, that way it doesn't start with the wrong one</summary>
    public static SettingEntry ToggleWith(string label, Func<bool> get, Action<bool> set, Action drawAmount, string description = "", params string[] keywords)
        => Custom(label, () =>
        {
            var start = ImGui.GetCursorScreenPos().X;
            var value = get();
            if (ImGui.Checkbox(label, ref value))
                set(value);
            PushRight(start, DefaultWidth);
            drawAmount();
        }, description, keywords);

    private static void PushRight(float start, float width)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var end = ControlsEnd > 0 ? ControlsEnd : start + 320f * scale; // No page around it, so there's nothing to line up with
        ImGui.SameLine();

        var pos = ImGui.GetCursorScreenPos();
        ImGui.SetCursorScreenPos(pos with { X = MathF.Max(pos.X, end - width * scale) });
        ImGui.SetNextItemWidth(width * scale);
    }
}
