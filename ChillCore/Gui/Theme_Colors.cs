using Dalamud.Interface.Colors;
using Dalamud.Interface.Utility.Raii;

namespace ChillCore.Gui;

public static class Theme_Colors
{
    /// <summary>
    /// If things should be using my ice colors, or just the normal ImGui style <br></br>
    /// Uses whichever config you gave to <see cref="IceUi.Init"/>
    /// </summary>
    public static bool UseIceTheme
    {
        get => IceUi.Config.UseIceTheme;
        set => IceUi.Config.UseIceTheme = value;
    }

    // ---- Base palette ----
    public static readonly Vector4 IceBlue = new Vector4(0.7f, 0.85f, 1.0f, 1.0f);
    public static readonly Vector4 DarkIceBlue = new Vector4(0.3f, 0.5f, 0.7f, 1.0f);
    public static readonly Vector4 DeepIceBlue = new Vector4(0.15f, 0.25f, 0.4f, 1.0f);
    public static readonly Vector4 FrostWhite = new Vector4(0.95f, 0.97f, 1.0f, 1.0f);
    public static readonly Vector4 TranslucentIce = new Vector4(0.8f, 0.9f, 1.0f, 0.15f);
    public static readonly Vector4 DarkSlate = new Vector4(0.12f, 0.14f, 0.18f, 0.9f);
    public static readonly Vector4 LightSlate = new Vector4(0.22f, 0.26f, 0.33f, 0.9f);

    // Helpers to make the colors fit in with the rest of the base colors from above ^

    internal static Vector4 WithAlpha(Vector4 c, float alpha)
        => new Vector4(c.X, c.Y, c.Z, alpha);

    // Makes a color lighter, based on how far it is from being white
    // That way it looks right no matter if the color was dark or already pretty light
    private static Vector4 LightenRel(Vector4 c, float t)
        => new Vector4(
            c.X + (1.0f - c.X) * t,
            c.Y + (1.0f - c.Y) * t,
            c.Z + (1.0f - c.Z) * t,
            c.W);

    // How much lighter things get when you hover/click on them. Using the same numbers everywhere,
    // that way every color changes by about the same amount
    private const float HoverT = 0.15f;
    private const float ActiveT = 0.28f;

    private const float HeaderHoverT = 0.08f;
    private const float HeaderActiveT = 0.15f;

    // Sidebar Accent (specifically for the table cell)
    public static readonly Vector4 SidebarAccent = IceBlue;

    // Color for when something is on/active. Works the same way that SidebarAccent does
    public static readonly Vector4 OnAccent = FrostWhite;
    public static readonly Vector4 OnAccentSubtle = LightenRel(DarkIceBlue, 0.45f); // brighter ice blue, that way it doesn't clash with everything else

    // Buttons
    public static readonly Vector4 ButtonBg = DarkIceBlue;
    public static readonly Vector4 ButtonHovered = LightenRel(DarkIceBlue, HoverT);
    public static readonly Vector4 ButtonActive = LightenRel(DarkIceBlue, ActiveT);

    // Header
    public static readonly Vector4 HeaderBg = WithAlpha(DarkIceBlue, 0.55f);
    public static readonly Vector4 HeaderHovered = WithAlpha(LightenRel(DarkIceBlue, HeaderHoverT), 0.6f);
    public static readonly Vector4 HeaderActive = WithAlpha(LightenRel(DarkIceBlue, HeaderActiveT), 0.65f);

    // Frame
    public static readonly Vector4 FrameBg = WithAlpha(LightSlate, 1.0f);
    public static readonly Vector4 FrameBgHovered = LightenRel(FrameBg, HoverT * 0.6f);
    public static readonly Vector4 FrameBgActive = LightenRel(FrameBg, ActiveT * 0.6f);

    // Child
    public static readonly Vector4 ChildBg = WithAlpha(DarkSlate, 0.7f);
    public static readonly Vector4 PopupBg = WithAlpha(DarkSlate, 1.0f);
    public static readonly Vector4 PopupBorder = WithAlpha(DarkIceBlue, 0.9f);

    // ---- Accents (ice blue if the theme is on, otherwise Dalamud gold) ----

    /// <summary>Accent color for whichever sidebar tab is selected</summary>
    public static Vector4 Accent => UseIceTheme ? SidebarAccent : ImGuiColors.ParsedGold;

    /// <summary>Border color for toggles that are on</summary>
    public static Vector4 OnBorder => UseIceTheme ? OnAccentSubtle : ImGuiColors.ParsedGold;

    // ---- Actually applying the theme ----

    /// <summary>
    /// Applies the Ice theme (colors + rounded frames) to everything until it's disposed <br></br>
    /// Returns null if the theme is off, so can always just do <c>using var theme = Theme_Colors.PushIceTheme();</c> and not worry about it
    /// </summary>
    public static IDisposable? PushIceTheme()
    {
        if (!UseIceTheme)
            return null;

        var colors = ImRaii.PushColor(ImGuiCol.ChildBg, ChildBg)
            .Push(ImGuiCol.WindowBg, DarkSlate)
            .Push(ImGuiCol.Header, HeaderBg)
            .Push(ImGuiCol.HeaderHovered, HeaderHovered)
            .Push(ImGuiCol.HeaderActive, HeaderActive)
            .Push(ImGuiCol.Button, ButtonBg)
            .Push(ImGuiCol.ButtonHovered, ButtonHovered)
            .Push(ImGuiCol.ButtonActive, ButtonActive)
            .Push(ImGuiCol.FrameBg, FrameBg)
            .Push(ImGuiCol.FrameBgHovered, FrameBgHovered)
            .Push(ImGuiCol.FrameBgActive, FrameBgActive)
            .Push(ImGuiCol.CheckMark, IceBlue)
            .Push(ImGuiCol.Text, FrostWhite)
            .Push(ImGuiCol.PopupBg, PopupBg);

        var style = ImRaii.PushStyle(ImGuiStyleVar.FrameRounding, 4.0f);
        return new ThemeScope(colors, style);
    }

    /// <summary>
    /// Ice colors, but for the window itself (background, title bar, border, resize grip) <br></br>
    /// Begin() is what reads these, so it needs to be pushed in PreDraw and then disposed in PostDraw. <br></br>
    /// If you do it inside of Draw() it's already too late, and only the stuff in the window gets it. Also null if the theme is off
    /// </summary>
    public static IDisposable? PushIceWindowChrome()
    {
        if (!UseIceTheme)
            return null;

        return ImRaii.PushColor(ImGuiCol.WindowBg, DarkSlate)
            .Push(ImGuiCol.TitleBg, DeepIceBlue)
            .Push(ImGuiCol.TitleBgActive, DarkIceBlue)
            .Push(ImGuiCol.TitleBgCollapsed, DeepIceBlue)
            .Push(ImGuiCol.Border, PopupBorder)
            .Push(ImGuiCol.ResizeGrip, WithAlpha(DarkIceBlue, 0.4f))
            .Push(ImGuiCol.ResizeGripHovered, WithAlpha(ButtonHovered, 0.7f))
            .Push(ImGuiCol.ResizeGripActive, ButtonActive);
    }

    /// <summary>JUST the child window background. Null if the theme is off</summary>
    public static IDisposable? PushChildBg()
        => UseIceTheme ? ImRaii.PushColor(ImGuiCol.ChildBg, ChildBg) : null;

    private sealed class ThemeScope(IDisposable colors, IDisposable style) : IDisposable
    {
        public void Dispose()
        {
            style.Dispose();
            colors.Dispose();
        }
    }

    // ---- Text with the theme on it ----

    /// <summary>Header bar that's filled in + goes the full width, with the text centered</summary>
    public static void CustomHeader(string text, float width, float height = 30f)
    {
        var cursorPos = ImGui.GetCursorPos();
        var drawList = ImGui.GetWindowDrawList();
        var screenPos = ImGui.GetCursorScreenPos();
        var headerColor = UseIceTheme ? ImGui.GetColorU32(DeepIceBlue) : ImGui.GetColorU32(ImGuiCol.Header);

        drawList.AddRectFilled(screenPos, new Vector2(screenPos.X + width, screenPos.Y + height), headerColor);

        var textSize = ImGui.CalcTextSize(text);
        var textPos = new Vector2(screenPos.X + (width - textSize.X) / 2f, screenPos.Y + (height - textSize.Y) / 2f);
        var textColor = UseIceTheme ? ImGui.GetColorU32(FrostWhite) : ImGui.GetColorU32(ImGuiCol.Text);
        drawList.AddText(textPos, textColor, text);

        // Moving the cursor past the header + holding the space for it
        ImGui.SetCursorPos(new Vector2(cursorPos.X, cursorPos.Y + height));
        ImGui.Dummy(new Vector2(width, 0));
    }

    /// <summary>Text in the accent color if the ice theme is on, otherwise it's just the normal text color</summary>
    public static void HeaderText(string text)
    {
        var color = UseIceTheme ? IceBlue : ImGui.GetStyle().Colors[(int)ImGuiCol.Text];
        IceGui.Text(color, text);
    }
}
