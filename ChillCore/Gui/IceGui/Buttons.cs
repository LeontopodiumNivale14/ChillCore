using Dalamud.Interface.Colors;
using Dalamud.Interface.Components;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Interface.Utility.Raii;

namespace ChillCore.Gui;

public static partial class IceGui
{
    private static readonly Vector4 OffTint = new(0.6f, 0.6f, 0.6f, 0.7f);
    private static readonly Vector4 OnGreen = new(0.35f, 0.85f, 0.4f, 1f);

    // Border colour for "on" state: ice accent when the theme is on, Dalamud gold otherwise.
    private static uint OnBorderColor
        => Theme_Colors.UseIceTheme
            ? ImGui.GetColorU32(Theme_Colors.OnAccentSubtle)
            : ImGui.GetColorU32(ImGuiColors.ParsedGold);

    /// <summary>Button with a game icon (crisply resampled to frame height) followed by a label.</summary>
    public static bool ImageButtonWithText(uint iconId, string label, string id, float padding = 4f, float sidePadding = 4f)
    {
        var iconHeight = (int)MathF.Round(ImGui.GetFrameHeight() - sidePadding);
        if (GameIcons.TryGetScaledIcon(iconId, iconHeight, out var texture))
            return ImageButtonWithText(texture!, label, id, new Vector2(iconHeight, iconHeight), padding, sidePadding);

        return ImGui.Button($"{label}##{id}");
    }

    public static bool ImageButtonWithText(IDalamudTextureWrap texture, string label, string id, Vector2 imageSize, float padding = 4f, float sidePadding = 4f)
        => DrawImageButtonWithText(texture, label, id, imageSize, null, padding, sidePadding);

    /// <summary>Same as above, but the border/tint shows an on/off state.</summary>
    public static bool ImageButtonWithText(uint iconId, string label, string id, bool isOn, float padding = 4f, float sidePadding = 4f)
    {
        var iconHeight = (int)MathF.Round(ImGui.GetFrameHeight() - sidePadding);
        if (!GameIcons.TryGetScaledIcon(iconId, iconHeight, out var texture))
            return ImGui.Button($"{label}##{id}");

        return ImageButtonWithText(texture!, label, id, new Vector2(iconHeight, iconHeight), isOn, padding, sidePadding);
    }

    public static bool ImageButtonWithText(IDalamudTextureWrap texture, string label, string id, Vector2 imageSize, bool isOn, float padding = 4f, float sidePadding = 4f)
        => DrawImageButtonWithText(texture, label, id, imageSize, isOn, padding, sidePadding);

    private static bool DrawImageButtonWithText(IDalamudTextureWrap texture, string label, string id, Vector2 imageSize, bool? isOn, float padding, float sidePadding)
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

        var bgColor = active ? ImGui.GetColorU32(ImGuiCol.ButtonActive)
                    : hovered ? ImGui.GetColorU32(ImGuiCol.ButtonHovered)
                    : ImGui.GetColorU32(ImGuiCol.Button);
        drawList.AddRectFilled(pos, pos + buttonSize, bgColor, rounding);

        var on = isOn == true;
        var borderColor = on ? ImGui.GetColorU32(OnGreen) : ImGui.GetColorU32(ImGuiCol.Border);
        drawList.AddRect(pos, pos + buttonSize, borderColor, rounding, ImDrawFlags.None, on ? 1.5f : 1f);

        var imageTint = isOn == false ? ImGui.GetColorU32(OffTint) : ImGui.GetColorU32(Vector4.One);
        var imagePos = new Vector2(pos.X + sidePadding, pos.Y + (frameHeight - scaledImage.Y) / 2f);
        drawList.AddImage(texture.Handle, imagePos, imagePos + scaledImage, Vector2.Zero, Vector2.One, imageTint);

        var textPos = new Vector2(imagePos.X + scaledImage.X + padding, pos.Y + (frameHeight - textSize.Y) / 2f);
        drawList.AddText(textPos, ImGui.GetColorU32(ImGuiCol.Text), label);

        return clicked;
    }

    /// <summary>Square button showing just a game icon. <paramref name="isOn"/> null = plain button, true/false = toggle look.</summary>
    public static bool ImageButton(uint iconId, string id, bool? isOn = null, float sidePadding = 4f)
    {
        var iconHeight = (int)MathF.Round(ImGui.GetFrameHeight() - sidePadding);
        if (GameIcons.TryGetScaledIcon(iconId, iconHeight, out var texture))
            return ImageButton(texture!, id, new Vector2(iconHeight, iconHeight), isOn, sidePadding);

        return ImGui.Button($"##{id}");
    }

    public static bool ImageButton(IDalamudTextureWrap texture, string id, Vector2 imageSize, bool? isOn, float sidePadding = 4f)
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

        var bgColor = isOn == false ? ImGui.GetColorU32(ImGuiCol.Button, 0.5f) // dimmed, disabled-looking
                    : active ? ImGui.GetColorU32(ImGuiCol.ButtonActive)
                    : hovered ? ImGui.GetColorU32(ImGuiCol.ButtonHovered)
                    : ImGui.GetColorU32(ImGuiCol.Button);
        drawList.AddRectFilled(pos, pos + buttonSize, bgColor, rounding);

        var borderColor = isOn == true ? OnBorderColor : ImGui.GetColorU32(ImGuiCol.Border);
        drawList.AddRect(pos, pos + buttonSize, borderColor, rounding, ImDrawFlags.None, isOn == true ? 1.5f : 1f);

        var imageTint = isOn == false ? ImGui.GetColorU32(OffTint) : ImGui.GetColorU32(Vector4.One);
        var imagePos = new Vector2(pos.X + sidePadding, pos.Y + (frameHeight - scaledImage.Y) / 2f);
        drawList.AddImage(texture.Handle, imagePos, imagePos + scaledImage, Vector2.Zero, Vector2.One, imageTint);

        return clicked;
    }

    /// <summary>FontAwesome icon button that flips <paramref name="value"/> when clicked.</summary>
    public static bool IconToggle(FontAwesomeIcon icon, string id, ref bool value, string? tooltip = null)
    {
        bool clicked;
        using (ImRaii.PushColor(ImGuiCol.Border, value ? OnBorderColor : ImGui.GetColorU32(ImGuiCol.Border)))
        using (ImRaii.PushColor(ImGuiCol.Button, ImGui.GetColorU32(ImGuiCol.Button, 0.5f), !value))
        using (ImRaii.PushColor(ImGuiCol.Text, OffTint, !value))
        using (ImRaii.PushStyle(ImGuiStyleVar.FrameBorderSize, value ? 1.5f : 1f))
        {
            clicked = ImGuiComponents.IconButton(id, icon);
        }

        if (ImGui.IsItemHovered() && !string.IsNullOrEmpty(tooltip))
            ImGui.SetTooltip(tooltip);

        if (!clicked)
            return false;

        value = !value;
        return true;
    }

    /// <summary>
    /// Progress bar with a blue→green gradient fill, or a full brass→gold bar once current reaches needed.
    /// <paramref name="size"/> defaults to full available width × 10px.
    /// </summary>
    public static void Draw_XPBar(float current, float needed, string? label = null, Vector2? size = null)
    {
        if (label != null)
            ImGui.TextWrapped(label);

        var pos = ImGui.GetCursorScreenPos();
        var drawList = ImGui.GetWindowDrawList();
        var actualSize = size ?? new Vector2(ImGui.GetContentRegionAvail().X, 10);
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

        // Reset to captured pos before Dummy so manual cursor shifts don't double-advance.
        ImGui.SetCursorScreenPos(pos);
        ImGui.Dummy(actualSize);
    }
}
