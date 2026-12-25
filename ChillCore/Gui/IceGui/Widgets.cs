using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using System.Collections.Generic;

namespace ChillCore.Gui;

/// <summary>
/// Marks a spot on a <see cref="IceGui.VerticalBar"/> that you're waiting to hit (ex: "need 400 GP before using X")
/// </summary>
/// <param name="Value">Where the line goes</param>
/// <param name="Reason">First line of the tooltip</param>
/// <param name="Unit">Goes after the numbers in the tooltip, ex: "GP"</param>
/// <param name="IsMet">In case you need your own check for it. Otherwise it's just if current is at Value or higher</param>
public readonly record struct BarThreshold(float Value, string Reason, string Unit = "", Func<float, bool>? IsMet = null);

public static partial class IceGui
{
    private static readonly Vector4 PercentLow = new(0.90f, 0.30f, 0.30f, 1f);  // Red
    private static readonly Vector4 PercentMid = new(0.95f, 0.80f, 0.30f, 1f);  // Yellow
    private static readonly Vector4 PercentHigh = new(0.35f, 0.85f, 0.45f, 1f); // Green
    private static readonly Vector4 Gold = new(1.0f, 0.78f, 0.2f, 1.0f);

    /// <summary>Text that actually lines up with the buttons/checkboxes in the same table row</summary>
    public static void Table_VertCenterText(string text)
    {
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted(text);
    }

    /// <summary>Red -> yellow -> green, goes from 0 to 1</summary>
    public static Vector4 PercentColor(float fraction)
    {
        fraction = Math.Clamp(fraction, 0f, 1f);
        return fraction < 0.5f
            ? Vector4.Lerp(PercentLow, PercentMid, fraction * 2f)
            : Vector4.Lerp(PercentMid, PercentHigh, (fraction - 0.5f) * 2f);
    }

    /// <summary>Small little circle, centered with whatever text/buttons are on the same line. Red if you don't give it a color</summary>
    public static void StatusDot(float radius = 5f, Vector4? color = null)
    {
        var pos = ImGui.GetCursorScreenPos();
        var diameter = radius * 2f;
        var slotHeight = MathF.Max(diameter, ImGui.GetFrameHeight());

        ImGui.Dummy(new Vector2(diameter, slotHeight));

        var center = new Vector2(pos.X + radius, pos.Y + slotHeight * 0.5f);
        ImGui.GetWindowDrawList().AddCircleFilled(center, radius, ImGui.GetColorU32(color ?? PercentLow), 0);
    }

    /// <summary>Rounded label with a tint to it (status text and stuff like that). IsItemHovered works on it</summary>
    public static void Chip(string label, Vector4 color)
    {
        var drawList = ImGui.GetWindowDrawList();
        var padding = new Vector2(8, 2) * ImGuiHelpers.GlobalScale;
        var size = ImGui.CalcTextSize(label) + padding * 2;
        var pos = ImGui.GetCursorScreenPos();
        var rounding = size.Y / 2;

        drawList.AddRectFilled(pos, pos + size, ImGui.GetColorU32(color with { W = 0.20f }), rounding);
        drawList.AddRect(pos, pos + size, ImGui.GetColorU32(color with { W = 0.70f }), rounding);
        drawList.AddText(pos + padding, ImGui.GetColorU32(color), label);

        ImGui.Dummy(size);
    }

    #region Bars
    // Everything that isn't the actual bar: 3 lines of text, 2 gaps, and then the padding
    private static float VerticalBarChrome(bool framed, float padding)
        => ImGui.GetTextLineHeight() * 3f + ImGui.GetStyle().ItemSpacing.Y * 2f + (framed ? padding : 0f) * 2f;

    /// <summary>How tall <see cref="VerticalBar"/> is going to be in total. Give it the same things you're giving the bar</summary>
    public static float VerticalBarHeight(Vector2? barSize = null, bool framed = true, float padding = 6f)
        => (barSize ?? new Vector2(22f, 80f)).Y + VerticalBarChrome(framed, padding);

    /// <summary>
    /// Vertical bar w/ a label on top, and "current / max" below it. Uses <see cref="PercentColor"/> unless you give it a color
    /// </summary>
    /// <param name="totalHeight">Stretches the bar so the whole thing is this tall. Won't go smaller than its normal size though</param>
    /// <param name="threshold">Optional line across the bar w/ a tooltip. Pulses until you've hit it</param>
    public static void VerticalBar(string label, float current, float max, Vector2? barSize = null, Vector4? colorOverride = null, bool framed = true, float padding = 6f, float? totalHeight = null, BarThreshold? threshold = null)
    {
        var size = barSize ?? new Vector2(22f, 80f);
        if (totalHeight is { } height)
            size.Y = Math.Max(height - VerticalBarChrome(framed, padding), size.Y);

        var fraction = max <= 0f ? 0f : Math.Clamp(current / max, 0f, 1f);
        var fillColor = colorOverride ?? PercentColor(fraction);

        var currentText = ((int)current).ToString("N0");
        var maxText = $"/ {(int)max:N0}";

        var labelSize = ImGui.CalcTextSize(label);
        var currentSize = ImGui.CalcTextSize(currentText);
        var maxSize = ImGui.CalcTextSize(maxText);

        var lineHeight = ImGui.GetTextLineHeight();
        var spacing = ImGui.GetStyle().ItemSpacing.Y;

        // Column is as wide as the widest thing in it, then everything gets centered inside of that
        var columnWidth = Math.Max(size.X, Math.Max(labelSize.X, Math.Max(currentSize.X, maxSize.X)));
        var contentHeight = lineHeight + spacing + size.Y + spacing + lineHeight + lineHeight;

        var pad = framed ? padding : 0f;
        var panelSize = new Vector2(columnWidth + pad * 2f, contentHeight + pad * 2f);

        var drawList = ImGui.GetWindowDrawList();
        var panelMin = ImGui.GetCursorScreenPos();
        var panelMax = panelMin + panelSize;

        ImGui.Dummy(panelSize);

        var pos = panelMin + new Vector2(pad, pad);
        float CenterX(float width) => pos.X + (columnWidth - width) * 0.5f;

        // Background + border of the panel. Needs to be first so everything else is on top of it
        if (framed)
        {
            var panelRounding = ImGui.GetStyle().ChildRounding;
            drawList.AddRectFilled(panelMin, panelMax, ImGui.GetColorU32(ImGuiCol.ChildBg), panelRounding);
            drawList.AddRect(panelMin, panelMax, ImGui.GetColorU32(ImGuiCol.Border), panelRounding);
        }

        // Label
        var labelPos = new Vector2(CenterX(labelSize.X), pos.Y);
        drawList.AddText(labelPos, ImGui.GetColorU32(ImGuiCol.Text), label);

        // The bar itself + the fill
        var barMin = new Vector2(CenterX(size.X), labelPos.Y + lineHeight + spacing);
        var barMax = barMin + size;
        var rounding = size.X * 0.25f;

        drawList.AddRectFilled(barMin, barMax, ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.12f)), rounding);

        if (threshold is { } mark && max > 0f)
            DrawBarThreshold(drawList, mark, current, max, barMin, barMax);

        if (fraction > 0f)
        {
            var fillTop = barMax.Y - size.Y * fraction;
            drawList.AddRectFilled(new Vector2(barMin.X, fillTop), barMax, ImGui.GetColorU32(fillColor), rounding);
        }

        // Thin outline, that way you can still see the empty part of it
        drawList.AddRect(barMin, barMax, ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.25f)), rounding);

        // Current amount (same color as the fill), then the max (dimmed)
        var currentPos = new Vector2(CenterX(currentSize.X), barMax.Y + spacing);
        drawList.AddText(currentPos, ImGui.GetColorU32(fillColor), currentText);

        var maxPos = new Vector2(CenterX(maxSize.X), currentPos.Y + lineHeight);
        drawList.AddText(maxPos, ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.55f)), maxText);
    }

    private static void DrawBarThreshold(ImDrawListPtr drawList, BarThreshold mark, float current, float max, Vector2 barMin, Vector2 barMax)
    {
        var met = mark.IsMet?.Invoke(current) ?? current >= mark.Value;
        var markY = barMax.Y - (barMax.Y - barMin.Y) * Math.Clamp(mark.Value / max, 0f, 1f);

        // Pulses amber while we're waiting on it, then just goes green once it's there
        var pulse = 0.65f + 0.35f * (float)Math.Sin(ImGui.GetTime() * 4.0);
        var color = ImGui.GetColorU32(met ? new Vector4(0.4f, 0.85f, 0.45f, 0.6f) : new Vector4(1f, 0.7f, 0.15f, pulse));

        // Sticks out just a bit on both sides so it looks like a mark on a gauge
        const float overhang = 4f;
        drawList.AddLine(new Vector2(barMin.X - overhang, markY), new Vector2(barMax.X + overhang, markY), color, 2f);

        // Little notch on the left, that way you can still see it when the fill is covering the line
        drawList.AddTriangleFilled(
            new Vector2(barMin.X - overhang - 5f, markY - 4f),
            new Vector2(barMin.X - overhang - 5f, markY + 4f),
            new Vector2(barMin.X - overhang, markY),
            color);

        if (!ImGui.IsMouseHoveringRect(new Vector2(barMin.X - overhang - 5f, barMin.Y), new Vector2(barMax.X + overhang, barMax.Y)))
            return;

        var unit = mark.Unit.Length > 0 ? $" {mark.Unit}" : "";
        ImGui.SetTooltip(met
            ? $"{mark.Reason}\nThreshold reached ({(int)mark.Value:N0}{unit})"
            : $"{mark.Reason}\nWaiting for {(int)mark.Value:N0}{unit} ({(int)current:N0} now)");
    }

    /// <summary>Progress, but as a circle. Label goes in the middle, "current/max" goes below it</summary>
    public static void CircleBar(string label, int current, int max, float radius = 28f, float thickness = 4f, float valuePadding = 6f, uint? trackColor = null, uint? fillColor = null)
    {
        const float startAngle = -MathF.PI * 0.5f; // 12 o'clock
        var fraction = max > 0 ? Math.Clamp(current / (float)max, 0f, 1f) : 0f;

        var drawList = ImGui.GetWindowDrawList();
        var origin = ImGui.GetCursorScreenPos();

        var valueText = $"{current}/{max}";
        var valueSize = ImGui.CalcTextSize(valueText);
        var labelSize = ImGui.CalcTextSize(label);

        var ringSize = radius * 2f;
        var width = MathF.Max(ringSize, valueSize.X);
        ImGui.Dummy(new Vector2(width, ringSize + valuePadding + valueSize.Y));

        var center = new Vector2(origin.X + width * 0.5f, origin.Y + radius);
        var arcRadius = radius - thickness * 0.5f;

        drawList.AddCircle(center, arcRadius, trackColor ?? ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.12f)), 64, thickness);
        if (fraction > 0f)
        {
            drawList.PathClear();
            drawList.PathArcTo(center, arcRadius, startAngle, startAngle + MathF.PI * 2f * fraction, 64);
            drawList.PathStroke(fillColor ?? ImGui.GetColorU32(new Vector4(0.35f, 0.75f, 1f, 1f)), ImDrawFlags.None, thickness);
        }

        var textColor = ImGui.GetColorU32(ImGuiCol.Text);
        drawList.AddText(center - labelSize * 0.5f, textColor, label);
        drawList.AddText(new Vector2(origin.X + (width - valueSize.X) * 0.5f, origin.Y + ringSize + valuePadding), textColor, valueText);
    }
    #endregion

    #region Toggles / Groups
    /// <summary>
    /// Row of buttons made from an enum, one button for each value. Returns true on the frame that the selection changes
    /// </summary>
    /// <param name="labelSelector">In case you want your own label for each one, otherwise it's just the enum name</param>
    /// <param name="itemPadding">Padding on each side of the label (unscaled)</param>
    /// <param name="itemSpacing">Gap between each of the buttons (unscaled). 0 keeps them all touching</param>
    public static bool SegmentedControl<T>(string id, ref T selected, Func<T, string>? labelSelector = null, float itemPadding = 18f, float itemSpacing = 0f)
        where T : struct, Enum
    {
        var values = Enum.GetValues<T>();
        if (values.Length == 0)
            return false;

        var scale = ImGuiHelpers.GlobalScale;
        var style = ImGui.GetStyle();
        var drawList = ImGui.GetWindowDrawList();
        var comparer = EqualityComparer<T>.Default;

        var padding = itemPadding * scale;
        var spacing = itemSpacing * scale;
        var rounding = style.FrameRounding;
        var height = ImGui.GetFrameHeight();

        var useIce = Theme_Colors.UseIceTheme;
        var accent = useIce ? Theme_Colors.IceBlue : Gold;
        var barColor = ImGui.GetColorU32(useIce ? Theme_Colors.FrameBg : style.Colors[(int)ImGuiCol.FrameBg]);
        var selectedFill = ImGui.GetColorU32(useIce ? Theme_Colors.TranslucentIce : Theme_Colors.WithAlpha(accent, 0.20f));
        var hoverFill = ImGui.GetColorU32(useIce ? Theme_Colors.WithAlpha(Theme_Colors.TranslucentIce, 0.08f) : Theme_Colors.WithAlpha(accent, 0.10f));
        var textColor = ImGui.GetColorU32(useIce ? Theme_Colors.FrostWhite : style.Colors[(int)ImGuiCol.Text]);
        var dimTextColor = ImGui.GetColorU32(useIce ? Theme_Colors.WithAlpha(Theme_Colors.FrostWhite, 0.65f) : style.Colors[(int)ImGuiCol.TextDisabled]);

        // Need to measure everything first, since the background has to be drawn before the buttons
        var labels = new string[values.Length];
        var textSizes = new Vector2[values.Length];
        var totalWidth = spacing * (values.Length - 1);
        for (var i = 0; i < values.Length; i++)
        {
            labels[i] = labelSelector?.Invoke(values[i]) ?? values[i].ToString();
            textSizes[i] = ImGui.CalcTextSize(labels[i]);
            totalWidth += textSizes[i].X + padding * 2f;
        }

        var origin = ImGui.GetCursorScreenPos();
        drawList.AddRectFilled(origin, origin + new Vector2(totalWidth, height), barColor, rounding);

        var changed = false;
        var x = origin.X;

        using (ImRaii.PushId(id))
        {
            for (var i = 0; i < values.Length; i++)
            {
                var size = new Vector2(textSizes[i].X + padding * 2f, height);
                var min = new Vector2(x, origin.Y);
                var max = min + size;

                ImGui.SetCursorScreenPos(min);
                if (ImGui.InvisibleButton($"##seg{i}", size) && !comparer.Equals(selected, values[i]))
                {
                    selected = values[i];
                    changed = true;
                }
                var hovered = ImGui.IsItemHovered();
                var isSelected = comparer.Equals(selected, values[i]);

                if (isSelected)
                {
                    drawList.AddRectFilled(min, max, selectedFill, rounding);
                    drawList.AddRect(min, max, ImGui.GetColorU32(accent), rounding, ImDrawFlags.None, MathF.Max(1f, scale));
                }
                else if (hovered)
                {
                    drawList.AddRectFilled(min, max, hoverFill, rounding);
                }

                drawList.AddText(min + (size - textSizes[i]) * 0.5f, isSelected || hovered ? textColor : dimTextColor, labels[i]);
                x += size.X + spacing;
            }
        }

        // Moving the cursor past the whole bar
        ImGui.SetCursorScreenPos(origin);
        ImGui.Dummy(new Vector2(totalWidth, height));

        return changed;
    }

    /// <summary>On/off toggle that's shaped like a pill. Returns true on the frame that it changes. If you have the same label more than once, use "Label##id"</summary>
    public static bool ToggleChip(string label, ref bool value, string? tooltip = null, float itemPadding = 12f)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var style = ImGui.GetStyle();
        var drawList = ImGui.GetWindowDrawList();

        var hash = label.IndexOf("##", StringComparison.Ordinal);
        var text = hash >= 0 ? label[..hash] : label;

        var height = ImGui.GetFrameHeight();
        var rounding = height * 0.5f; // full pill
        var textSize = ImGui.CalcTextSize(text);
        var size = new Vector2(textSize.X + itemPadding * 2f * scale, height);
        var min = ImGui.GetCursorScreenPos();
        var max = min + size;

        var clicked = ImGui.InvisibleButton(label, size);
        if (clicked)
            value = !value;

        var hovered = ImGui.IsItemHovered();
        if (hovered && !string.IsNullOrEmpty(tooltip))
            ImGui.SetTooltip(tooltip);

        var useIce = Theme_Colors.UseIceTheme;
        var accent = useIce ? Theme_Colors.IceBlue : Gold;
        var baseText = useIce ? Theme_Colors.FrostWhite : style.Colors[(int)ImGuiCol.Text];
        var thickness = MathF.Max(1f, scale);
        var textPos = min + (size - textSize) * 0.5f;

        if (value)
        {
            var fill = useIce ? Theme_Colors.TranslucentIce : Theme_Colors.WithAlpha(accent, 0.20f);
            drawList.AddRectFilled(min, max, ImGui.GetColorU32(fill), rounding);
            drawList.AddRect(min, max, ImGui.GetColorU32(accent), rounding, ImDrawFlags.None, thickness);
            drawList.AddText(textPos, ImGui.GetColorU32(baseText), text);
            return clicked;
        }

        // When it's off, still give it a faint outline so you can tell it's something you can click
        if (hovered)
            drawList.AddRectFilled(min, max, ImGui.GetColorU32(Theme_Colors.WithAlpha(accent, 0.08f)), rounding);

        drawList.AddRect(min, max, ImGui.GetColorU32(Theme_Colors.WithAlpha(baseText, 0.25f)), rounding, ImDrawFlags.None, thickness);
        drawList.AddText(textPos, ImGui.GetColorU32(Theme_Colors.WithAlpha(baseText, hovered ? 1f : 0.65f)), text);
        return clicked;
    }

    /// <summary>
    /// Card w/ a border and a header, sizes itself to whatever you put inside of it. Need to keep <paramref name="height"/> in a field so it remembers it for the next frame <br></br>
    /// Also sets its own background, otherwise the see-through ones start stacking when you put a card in a card
    /// </summary>
    public static void SettingsGroup(string title, float width, ref float height, Action drawContent)
    {
        var cardBg = Theme_Colors.UseIceTheme ? Theme_Colors.TranslucentIce : new Vector4(1f, 1f, 1f, 0.04f);
        using var bg = ImRaii.PushColor(ImGuiCol.ChildBg, cardBg);
        using var child = ImRaii.Child($"##group_{title}", new Vector2(width, height), true);
        if (!child.Success)
            return;

        Theme_Colors.HeaderText(title);
        ImGui.Spacing();

        drawContent();

        height = ImGui.GetCursorPosY() + ImGui.GetStyle().WindowPadding.Y;
    }
    #endregion
}
