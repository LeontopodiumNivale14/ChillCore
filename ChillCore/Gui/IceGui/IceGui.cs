using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;

namespace ChillCore.Gui;

// Ported subset of ECommons' ImGuiEx (MIT, NightmareXIV). Same signatures as the ECommons versions.

public static partial class IceGui
{
    #region Text
    public static void Text(string s) => ImGui.TextUnformatted(s);

    public static void Text(Vector4 col, string s)
    {
        using (ImRaii.PushColor(ImGuiCol.Text, col))
            ImGui.TextUnformatted(s);
    }

    public static void Text(Vector4? col, string s)
    {
        using (ImRaii.PushColor(ImGuiCol.Text, col ?? default, col.HasValue))
            ImGui.TextUnformatted(s);
    }

    public static void Text(uint col, string s)
    {
        using (ImRaii.PushColor(ImGuiCol.Text, col))
            ImGui.TextUnformatted(s);
    }

    public static void Icon(FontAwesomeIcon icon) => Icon(ImGui.GetStyle().Colors[(int)ImGuiCol.Text], icon);

    public static void Icon(Vector4 col, FontAwesomeIcon icon)
    {
        using (ImRaii.PushFont(UiBuilder.IconFont))
            Text(col, icon.ToIconString());
    }
    #endregion

    #region Buttons
    public static bool Button(string label, bool enabled = true)
    {
        using (ImRaii.PushStyle(ImGuiStyleVar.Alpha, ImGui.GetStyle().Alpha * 0.6f, !enabled))
            return ImGui.Button(label) && enabled;
    }

    public static bool Button(string label, Vector2 size, bool enabled = true)
    {
        using (ImRaii.PushStyle(ImGuiStyleVar.Alpha, ImGui.GetStyle().Alpha * 0.6f, !enabled))
            return ImGui.Button(label, size) && enabled;
    }

    public static bool IconButton(FontAwesomeIcon icon, string id = "ChillCoreButton", Vector2 size = default, bool enabled = true)
        => IconButton(icon.ToIconString(), id, size, enabled);

    public static bool IconButton(string icon, string id = "ChillCoreButton", Vector2 size = default, bool enabled = true)
    {
        using (ImRaii.PushFont(UiBuilder.IconFont))
        using (ImRaii.PushStyle(ImGuiStyleVar.Alpha, ImGui.GetStyle().Alpha * 0.6f, !enabled))
            return ImGui.Button($"{icon}##{icon}-{id}", size) && enabled;
    }

    /// <summary>
    /// Button with an icon and text, both of them centered. Anything after a '#' in <paramref name="id"/> gets hidden <br></br>
    /// (so if you just want the icon, "##Foo" works and it still has its own id)
    /// </summary>
    public static bool IconButtonWithText(FontAwesomeIcon icon, string id, bool enabled = true, Vector4? defaultColor = null, Vector4? activeColor = null, Vector4? hoveredColor = null, Vector2? size = null, bool scaling = true)
    {
        using var alpha = ImRaii.PushStyle(ImGuiStyleVar.Alpha, ImGui.GetStyle().Alpha * 0.6f, !enabled);
        using var col = ImRaii.PushColor(ImGuiCol.Button, defaultColor ?? default, defaultColor.HasValue)
            .Push(ImGuiCol.ButtonActive, activeColor ?? default, activeColor.HasValue)
            .Push(ImGuiCol.ButtonHovered, hoveredColor ?? default, hoveredColor.HasValue);

        if (size.HasValue && scaling)
            size *= ImGuiHelpers.GlobalScale;

        Vector2 iconSize;
        using (ImRaii.PushFont(UiBuilder.IconFont))
            iconSize = ImGui.CalcTextSize(icon.ToIconString());

        var text = id.Contains('#') ? id[..id.IndexOf('#', StringComparison.Ordinal)] : id;
        var textSize = ImGui.CalcTextSize(text);
        var framePadding = ImGui.GetStyle().FramePadding;
        var iconPadding = text.Length > 0 ? 3 * ImGuiHelpers.GlobalScale : 0;
        var cursor = ImGui.GetCursorScreenPos();

        var buttonWidth = size is { X: not 0 } ? size.Value.X : iconSize.X + textSize.X + (framePadding.X * 2) + iconPadding;
        var buttonHeight = size is { Y: not 0 } ? size.Value.Y : ImGui.GetFrameHeight();

        bool clicked;
        using (ImRaii.PushId(id))
            clicked = ImGui.Button(string.Empty, new Vector2(buttonWidth, buttonHeight));

        var contentWidth = iconSize.X + iconPadding + textSize.X;
        var iconPos = new Vector2(cursor.X + (buttonWidth - contentWidth) / 2f, cursor.Y + (buttonHeight - iconSize.Y) / 2f);
        var textPos = new Vector2(iconPos.X + iconSize.X + iconPadding, cursor.Y + (buttonHeight - textSize.Y) / 2f);

        var dl = ImGui.GetWindowDrawList();
        var textColor = ImGui.GetColorU32(ImGuiCol.Text);
        using (ImRaii.PushFont(UiBuilder.IconFont))
            dl.AddText(iconPos, textColor, icon.ToIconString());
        dl.AddText(textPos, textColor, text);

        return clicked && enabled;
    }
    #endregion

    #region Colors
    public static Vector4 Vector4FromRGB(uint col, float alpha = 1.0f)
    {
        var r = ((col >> 16) & 0xFF) / 255f;
        var g = ((col >> 8) & 0xFF) / 255f;
        var b = (col & 0xFF) / 255f;
        return new Vector4(r, g, b, alpha);
    }

    public static Vector4 Vector4FromRGBA(uint col)
    {
        var r = ((col >> 24) & 0xFF) / 255f;
        var g = ((col >> 16) & 0xFF) / 255f;
        var b = ((col >> 8) & 0xFF) / 255f;
        var a = (col & 0xFF) / 255f;
        return new Vector4(r, g, b, a);
    }
    #endregion
}
