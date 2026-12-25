using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Interface.Utility.Raii;

namespace ChillCore.Gui;

public static partial class IceGui
{
    private static readonly Vector4 OffTint = new(0.6f, 0.6f, 0.6f, 0.7f);

    // Border color for when it's on. Ice blue if you're using my theme, otherwise just the normal Dalamud gold
    private static uint OnBorderColor => ImGui.GetColorU32(Theme_Colors.OnBorder);

    /// <summary>Button with a game icon + a label after it. Icon gets resized to fit the button, so it's not blurry</summary>
    public static bool ImageButtonWithText(uint iconId, string label, string id, float padding = 4f, float sidePadding = 4f)
    {
        var iconHeight = (int)MathF.Round(ImGui.GetFrameHeight() - sidePadding);
        // If the icon is still loading (or just doesn't exist) then this is null. Still draws the button, just without the picture
        GameIcons.TryGetScaledIcon(iconId, iconHeight, out var texture);
        return DrawImageButtonWithText(texture, label, id, new Vector2(iconHeight, iconHeight), null, padding, sidePadding);
    }

    public static bool ImageButtonWithText(IDalamudTextureWrap texture, string label, string id, Vector2 imageSize, float padding = 4f, float sidePadding = 4f)
        => DrawImageButtonWithText(texture, label, id, imageSize, null, padding, sidePadding);

    /// <summary>Same as the one above, but the border/tint shows if it's on or off</summary>
    public static bool ImageButtonWithText(uint iconId, string label, string id, bool? isOn, float padding = 4f, float sidePadding = 4f)
    {
        var iconHeight = (int)MathF.Round(ImGui.GetFrameHeight() - sidePadding);
        GameIcons.TryGetScaledIcon(iconId, iconHeight, out var texture);
        return DrawImageButtonWithText(texture, label, id, new Vector2(iconHeight, iconHeight), isOn, padding, sidePadding);
    }

    public static bool ImageButtonWithText(IDalamudTextureWrap texture, string label, string id, Vector2 imageSize, bool? isOn, float padding = 4f, float sidePadding = 4f)
        => DrawImageButtonWithText(texture, label, id, imageSize, isOn, padding, sidePadding);

    private static bool DrawImageButtonWithText(IDalamudTextureWrap? texture, string label, string id, Vector2 imageSize, bool? isOn, float padding, float sidePadding)
    {
        var frameHeight = ImGui.GetFrameHeight();
        var textSize = ImGui.CalcTextSize(label);

        var iconHeight = frameHeight - sidePadding;
        var scaledImage = new Vector2(iconHeight * (imageSize.X / imageSize.Y), iconHeight);
        var buttonSize = new Vector2(sidePadding + scaledImage.X + padding + textSize.X + sidePadding, frameHeight);

        var pos = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton($"##{id}", buttonSize);
        var hovered = ImGui.IsItemHovered();
        var active = ImGui.IsItemActive();

        var drawList = ImGui.GetWindowDrawList();
        var rounding = ImGui.GetStyle().FrameRounding;

        var bgColor = isOn == false ? ImGui.GetColorU32(ImGuiCol.Button, 0.5f) // dimmed so it looks off
                    : active ? ImGui.GetColorU32(ImGuiCol.ButtonActive)
                    : hovered ? ImGui.GetColorU32(ImGuiCol.ButtonHovered)
                    : ImGui.GetColorU32(ImGuiCol.Button);
        drawList.AddRectFilled(pos, pos + buttonSize, bgColor, rounding);

        var on = isOn == true;
        var borderColor = on ? OnBorderColor : ImGui.GetColorU32(ImGuiCol.Border);
        drawList.AddRect(pos, pos + buttonSize, borderColor, rounding, ImDrawFlags.None, on ? 1.5f : 1f);

        var imageTint = isOn == false ? ImGui.GetColorU32(OffTint) : ImGui.GetColorU32(Vector4.One);
        var imagePos = new Vector2(pos.X + sidePadding, pos.Y + (frameHeight - scaledImage.Y) / 2f);
        if (texture != null)
            drawList.AddImage(texture.Handle, imagePos, imagePos + scaledImage, Vector2.Zero, Vector2.One, imageTint);

        var textPos = new Vector2(imagePos.X + scaledImage.X + padding, pos.Y + (frameHeight - textSize.Y) / 2f);
        drawList.AddText(textPos, ImGui.GetColorU32(ImGuiCol.Text), label);

        return clicked;
    }

    /// <summary>Square button that's JUST a game icon. <paramref name="isOn"/> => null = normal button, true/false = shows if it's on or off</summary>
    public static bool ImageButton(uint iconId, string id, bool? isOn = null, float sidePadding = 4f)
    {
        var iconHeight = (int)MathF.Round(ImGui.GetFrameHeight() - sidePadding);
        GameIcons.TryGetScaledIcon(iconId, iconHeight, out var texture);
        return ImageButton(texture, id, new Vector2(iconHeight, iconHeight), isOn, sidePadding);
    }

    public static bool ImageButton(IDalamudTextureWrap? texture, string id, Vector2 imageSize, bool? isOn, float sidePadding = 4f)
    {
        var frameHeight = ImGui.GetFrameHeight();
        var side = frameHeight - sidePadding;
        var scaledImage = new Vector2(side * (imageSize.X / imageSize.Y), side);
        var buttonSize = new Vector2(sidePadding + scaledImage.X + sidePadding, frameHeight);

        var pos = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton($"##{id}", buttonSize);
        var hovered = ImGui.IsItemHovered();
        var active = ImGui.IsItemActive();

        var drawList = ImGui.GetWindowDrawList();
        var rounding = ImGui.GetStyle().FrameRounding;

        var bgColor = isOn == false ? ImGui.GetColorU32(ImGuiCol.Button, 0.5f) // dimmed so it looks off
                    : active ? ImGui.GetColorU32(ImGuiCol.ButtonActive)
                    : hovered ? ImGui.GetColorU32(ImGuiCol.ButtonHovered)
                    : ImGui.GetColorU32(ImGuiCol.Button);
        drawList.AddRectFilled(pos, pos + buttonSize, bgColor, rounding);

        var borderColor = isOn == true ? OnBorderColor : ImGui.GetColorU32(ImGuiCol.Border);
        drawList.AddRect(pos, pos + buttonSize, borderColor, rounding, ImDrawFlags.None, isOn == true ? 1.5f : 1f);

        var imageTint = isOn == false ? ImGui.GetColorU32(OffTint) : ImGui.GetColorU32(Vector4.One);
        var imagePos = new Vector2(pos.X + sidePadding, pos.Y + (frameHeight - scaledImage.Y) / 2f);
        if (texture != null)
            drawList.AddImage(texture.Handle, imagePos, imagePos + scaledImage, Vector2.Zero, Vector2.One, imageTint);

        return clicked;
    }

    /// <summary>FontAwesome button that flips <paramref name="value"/> when you click it. Returns true on the frame that it changed</summary>
    public static bool IconToggle(FontAwesomeIcon icon, string id, ref bool value, string? tooltip = null, bool disabled = false, float sidePadding = 4f)
    {
        if (!IconToggle(icon, id, value, tooltip, disabled, sidePadding))
            return false;

        value = !value;
        return true;
    }

    /// <summary>
    /// Same look as ImageButton(isOn), just with a FontAwesome icon. Bright w/ the accent border when it's on, dimmed when it's off <br></br>
    /// This ONLY draws the state, you need to flip it yourself. Returns true on the frame it's clicked (never while it's disabled)
    /// </summary>
    public static bool IconToggle(FontAwesomeIcon icon, string id, bool isOn, string? tooltip = null, bool disabled = false, float sidePadding = 4f)
    {
        var frameHeight = ImGui.GetFrameHeight();
        var size = new Vector2(frameHeight + sidePadding, frameHeight);

        var pos = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton($"##{id}", size) && !disabled;
        var hovered = ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled);
        var active = ImGui.IsItemActive() && !disabled;

        if (hovered && !string.IsNullOrEmpty(tooltip))
            ImGui.SetTooltip(tooltip);

        var drawList = ImGui.GetWindowDrawList();
        var rounding = ImGui.GetStyle().FrameRounding;
        var lit = isOn && !disabled;

        var bg = !lit ? ImGui.GetColorU32(ImGuiCol.Button, hovered && !disabled ? 0.7f : 0.35f)
            : active ? ImGui.GetColorU32(ImGuiCol.ButtonActive)
            : hovered ? ImGui.GetColorU32(ImGuiCol.ButtonHovered)
            : ImGui.GetColorU32(ImGuiCol.Button);
        drawList.AddRectFilled(pos, pos + size, bg, rounding);
        drawList.AddRect(pos, pos + size, lit ? OnBorderColor : ImGui.GetColorU32(ImGuiCol.Border), rounding, ImDrawFlags.None, lit ? 1.5f : 1f);

        var textColor = ImGui.GetStyle().Colors[(int)ImGuiCol.Text];
        var iconColor = disabled ? Theme_Colors.WithAlpha(textColor, 0.25f)
            : isOn ? (Theme_Colors.UseIceTheme ? Theme_Colors.FrostWhite : textColor)
            : Theme_Colors.WithAlpha(textColor, hovered ? 0.8f : 0.45f);

        using (ImRaii.PushFont(UiBuilder.IconFont))
        {
            var iconStr = icon.ToIconString();
            var iconSize = ImGui.CalcTextSize(iconStr);
            drawList.AddText(pos + (size - iconSize) * 0.5f, ImGui.GetColorU32(iconColor), iconStr);
        }

        return clicked;
    }

    /// <summary>
    /// Progress bar. Goes blue -> green while it's filling, then the whole thing is brass -> gold once you've hit what's needed <br></br>
    /// <paramref name="size"/> => If you don't give it one, it's just the full width and 10px tall <br></br>
    /// <paramref name="showPercent"/> => Throws the percent on the right side of the label row
    /// </summary>
    public static void Draw_XPBar(float current, float needed, string? label = null, Vector2? size = null, bool showPercent = false)
    {
        var drawList = ImGui.GetWindowDrawList();
        var actualSize = size ?? new Vector2(ImGui.GetContentRegionAvail().X, 10);

        if (showPercent)
            XPBarHeader(current, needed, label, actualSize.X);
        else if (label != null)
            ImGui.TextWrapped(label);

        // Need to grab this after the label, that way the bar is below it
        var pos = ImGui.GetCursorScreenPos();
        var barEnd = pos + actualSize;

        drawList.AddRectFilled(pos, barEnd, ImGui.GetColorU32(new Vector4(0.15f, 0.15f, 0.15f, 1f)));

        var blue = ImGui.GetColorU32(new Vector4(0.2f, 0.6f, 1f, 1f));    // #3399ff
        var green = ImGui.GetColorU32(new Vector4(0.6f, 1f, 0.8f, 1f));   // #99ffcc
        var brass = ImGui.GetColorU32(new Vector4(0.71f, 0.55f, 0.18f, 1f)); // #b58d2e
        var gold = ImGui.GetColorU32(new Vector4(1f, 0.84f, 0f, 1f));     // #ffd600

        if (needed > 0 && current >= needed)
        {
            drawList.AddRectFilledMultiColor(pos, barEnd, brass, gold, gold, brass);
        }
        else if (needed > 0)
        {
            var filledWidth = actualSize.X * Math.Clamp(current / needed, 0f, 1f);
            if (filledWidth > 0f)
                drawList.AddRectFilledMultiColor(pos, new Vector2(pos.X + filledWidth, barEnd.Y), blue, green, green, blue);
        }

        // Putting the cursor back to where we started before the Dummy, otherwise it can end up moving twice
        ImGui.SetCursorScreenPos(pos);
        ImGui.Dummy(actualSize);
    }

    // Label on the left side, percent on the right
    private static void XPBarHeader(float current, float needed, string? label, float width)
    {
        var drawList = ImGui.GetWindowDrawList();
        var pos = ImGui.GetCursorScreenPos();
        var lineHeight = ImGui.GetTextLineHeight();

        // Rounding down here so 100% only shows up when it's ACTUALLY done (99.9% was close, but no)
        var complete = needed > 0 && current >= needed;
        var fraction = needed > 0 ? Math.Clamp(current / needed, 0f, 1f) : 0f;
        var percentText = $"{(int)MathF.Floor(fraction * 100f)}%";
        var percentWidth = ImGui.CalcTextSize(percentText).X;

        if (label != null)
        {
            // Cutting the label off if it's too long, that way it doesn't run underneath the percent
            var clipMax = new Vector2(pos.X + width - percentWidth - ImGui.GetStyle().ItemSpacing.X, pos.Y + lineHeight);
            drawList.PushClipRect(pos, clipMax, true);
            drawList.AddText(pos, ImGui.GetColorU32(ImGuiCol.Text), label);
            drawList.PopClipRect();
        }

        var percentColor = complete
            ? ImGui.GetColorU32(new Vector4(1f, 0.84f, 0f, 1f))
            : ImGui.GetColorU32(ImGuiCol.Text, 0.7f);
        drawList.AddText(new Vector2(pos.X + width - percentWidth, pos.Y), percentColor, percentText);

        ImGui.Dummy(new Vector2(width, lineHeight));
    }
}
