using ChillCore.Services;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;

namespace ChillCore.Gui.Windows;

public abstract partial class IceTabWindow<TTab>
{
    private static Vector4 CompactSelectedFill
        => Theme_Colors.UseIceTheme ? Theme_Colors.DeepIceBlue : ImGui.GetStyle().Colors[(int)ImGuiCol.Button];

    #region Header helpers

    /// <summary>
    /// Plugin icon, centered. Uses the embedded resources from your plugin, ex: "ChilledLeves.images.icon.png" <br></br>
    /// Shrinks itself down if the sidebar is collapsed
    /// </summary>
    protected void DrawPluginIcon(string resourcePath, float scale, bool compact)
    {
        // GetType() is the window from your plugin, so this looks in the plugin's dll and NOT ChillCore's
        var icon = Svc.Texture.GetFromManifestResource(GetType().Assembly, resourcePath).GetWrapOrEmpty();
        var width = ImGui.GetContentRegionAvail().X;

        if (compact)
            scale = MathF.Min(scale, (width - 8 * ImGuiHelpers.GlobalScale) / icon.Width);

        var size = new Vector2(icon.Width, icon.Height) * scale;
        ImGui.SetCursorPosX(ImGui.GetCursorPosX() + (width - size.X) / 2f);
        ImGui.Image(icon.Handle, size);
    }

    /// <summary>Separator, but with a bit of space around it</summary>
    protected static void SidebarSeparator()
    {
        ImGui.Dummy(new Vector2(0, 5));
        ImGui.Separator();
        ImGui.Dummy(new Vector2(0, 5));
    }

    #endregion

    private void DrawSidebar()
    {
        var compact = IceUi.Config.Compact_Icons;
        var width = (compact ? (IceUi.Config.Compact_Ui ? 52 : 62) : 200) * ImGuiHelpers.GlobalScale;

        using var sidebar = ImRaii.Child("CL_SidebarSelection", new Vector2(width, ImGui.GetContentRegionAvail().Y), true);
        if (!sidebar.Success)
            return;

        DrawSidebarHeader(compact);

        // Footer gets its space first, then the tab list gets whatever is left over
        DrawTabList(compact, MathF.Max(1f, ImGui.GetContentRegionAvail().Y - GetFooterHeight(compact)));
        DrawFooter(compact);
    }

    private void DrawTabList(bool compact, float height)
    {
        using var list = ImRaii.Child("CL_TabList", new Vector2(0, height), false, ImGuiWindowFlags.NoScrollbar);
        if (!list.Success)
            return;

        // This already takes scrolling into account, so where the tabs are saved at still lines up after you scroll
        var origin = ImGui.GetCursorScreenPos();
        var width = ImGui.GetContentRegionAvail().X;

        // Needs to be drawn first, that way it's behind the icons + labels
        UpdateAndDrawIndicator(origin, compact);

        if (compact)
        {
            foreach (var (id, tab) in Tabs)
            {
                if (IconTabButton(tab.Icon, tab.Label, tab.HoverHint, IsSelected(id)))
                    SelectTab(id);

                RecordTabRect(id, origin, false, width, 0f);
            }

            return;
        }

        using var table = ImRaii.Table("##tabList", 3, ImGuiTableFlags.None);
        if (!table)
            return;

        var scale = ImGuiHelpers.GlobalScale;
        ImGui.TableSetupColumn("accent", ImGuiTableColumnFlags.WidthFixed, 4 * scale);
        ImGui.TableSetupColumn("icon", ImGuiTableColumnFlags.WidthFixed, 24 * scale);
        ImGui.TableSetupColumn("label", ImGuiTableColumnFlags.WidthStretch);

        // Selectable is only one row tall, so padding it out so the box covers the whole row
        var padY = ImGui.GetStyle().CellPadding.Y;

        foreach (var (id, tab) in Tabs)
        {
            DrawTabRow(id, tab, IceUi.Config.Compact_Ui);
            RecordTabRect(id, origin, true, width, padY);
        }
    }

    private void DrawTabRow(TTab id, IceTab tab, bool small)
    {
        var isSelected = IsSelected(id);
        var paintSelected = isSelected && !_indicatorOwnsSelection;
        var scale = ImGuiHelpers.GlobalScale;
        var rowHeight = small ? ImGui.GetTextLineHeight() + 4 * scale : 25 * scale;

        ImGui.TableNextRow(ImGuiTableRowFlags.None, small ? rowHeight : 0f);

        // Column 0: accent bar (the sliding box draws this one while it's moving)
        ImGui.TableNextColumn();
        if (paintSelected)
            ImGui.TableSetBgColor(ImGuiTableBgTarget.CellBg, ImGui.GetColorU32(Theme_Colors.Accent));

        // Column 1: icon
        ImGui.TableNextColumn();
        if (small)
        {
            // Need to measure this with the icon font, otherwise it's not actually centered
            float iconHeight;
            using (ImRaii.PushFont(UiBuilder.IconFont))
                iconHeight = ImGui.GetTextLineHeight();
            ImGui.SetCursorPosY(ImGui.GetCursorPosY() + (rowHeight - iconHeight) * 0.5f);
        }
        else
        {
            ImGui.AlignTextToFramePadding();
        }
        ImGui.Dummy(new Vector2(0.1f));
        ImGui.SameLine();
        IceGui.Icon(tab.Icon);

        // Column 2: label + the selectable that covers the whole row
        ImGui.TableNextColumn();
        if (!small)
            ImGui.AlignTextToFramePadding();

        bool clicked;
        // Drawing the row background ourselves down below, that way it covers the accent + icon columns too
        using (ImRaii.PushColor(ImGuiCol.Header, Vector4.Zero)
            .Push(ImGuiCol.HeaderHovered, Vector4.Zero)
            .Push(ImGuiCol.HeaderActive, Vector4.Zero))
        using (ImRaii.PushStyle(ImGuiStyleVar.SelectableTextAlign, new Vector2(0f, 0.5f), small))
            clicked = ImGui.Selectable($"{tab.Label}##{id}", isSelected, ImGuiSelectableFlags.SpanAllColumns, new Vector2(0, rowHeight));

        var hovered = ImGui.IsItemHovered();
        if (paintSelected)
            ImGui.TableSetBgColor(ImGuiTableBgTarget.RowBg0, ImGui.GetColorU32(ImGuiCol.HeaderActive));
        else if (hovered && !isSelected)
            ImGui.TableSetBgColor(ImGuiTableBgTarget.RowBg0, ImGui.GetColorU32(ImGuiCol.HeaderHovered));

        if (hovered && tab.HoverHint.Length > 0)
            ImGui.SetTooltip(tab.HoverHint);

        if (clicked)
            SelectTab(id);
    }

    #region Footer

    private static float GetIconButtonSide(FontAwesomeIcon icon)
    {
        using var font = ImRaii.PushFont(UiBuilder.IconFont);
        var iconSize = ImGui.CalcTextSize(icon.ToIconString());

        // Compact_Ui = less padding around the icon
        // This can NOT be based on the available width. Scrollbar shows up -> buttons shrink -> scrollbar goes away -> buttons grow
        // -> scrollbar shows up again... and then it just flickers forever
        var padding = (IceUi.Config.Compact_Ui ? 4f : 9f) * ImGuiHelpers.GlobalScale;
        return MathF.Max(iconSize.X, iconSize.Y) + padding * 2f;
    }

    private float GetFooterHeight(bool compact)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var spacing = ImGui.GetStyle().ItemSpacing.Y;

        var side = GetIconButtonSide(FontAwesomeIcon.AngleDoubleLeft);
        var gap = (IceUi.Config.Compact_Ui ? 2f : 4f) * scale;
        var separator = spacing * 2f + 1f;
        var slack = 6f * scale;

        // If it's compact, the toggle goes above the footer tab. Otherwise they share the same row
        var buttons = side;
        if (compact && _footerTab is { } footer)
            buttons += gap + GetIconButtonSide(footer.Tab.Icon);

        return separator + buttons + spacing + slack;
    }

    private void DrawFooter(bool compact)
    {
        // The sliding box only does the tab list, so the footer buttons need to draw their own
        _indicatorOwnsSelection = false;

        ImGui.Separator();

        if (compact)
        {
            if (IconTabButton(FontAwesomeIcon.AngleDoubleRight, "Expand sidebar", string.Empty, false))
                ToggleCompact();

            if (_footerTab is { } tab && IconTabButton(tab.Tab.Icon, tab.Tab.Label, tab.Tab.HoverHint, IsSelected(tab.Id)))
                SelectTab(tab.Id);

            return;
        }

        if (_footerTab is { } footer)
        {
            var side = GetIconButtonSide(FontAwesomeIcon.AngleDoubleLeft);
            var rowWidth = MathF.Max(1f, ImGui.GetContentRegionAvail().X - side - ImGui.GetStyle().ItemSpacing.X);
            if (FooterRow(footer.Tab, new Vector2(rowWidth, side), IsSelected(footer.Id)))
                SelectTab(footer.Id);

            ImGui.SameLine();
        }

        if (IconTabButton(FontAwesomeIcon.AngleDoubleLeft, "Collapse sidebar", string.Empty, false))
            ToggleCompact();
    }

    private static void ToggleCompact()
    {
        IceUi.Config.Compact_Icons = !IceUi.Config.Compact_Icons;
        IceUi.Save();
    }

    private static bool FooterRow(IceTab tab, Vector2 size, bool isSelected)
    {
        var scale = ImGuiHelpers.GlobalScale;

        var pos = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton("##tab_footer", size);
        var hovered = ImGui.IsItemHovered();

        var drawList = ImGui.GetWindowDrawList();
        var rounding = ImGui.GetStyle().FrameRounding;
        var textColor = ImGui.GetColorU32(ImGuiCol.Text);

        // Background (same colors that the table rows use) + the accent bar
        var accentWidth = 4f * scale;
        if (isSelected)
        {
            drawList.AddRectFilled(pos, pos + size, ImGui.GetColorU32(ImGuiCol.HeaderActive), rounding);
            drawList.AddRectFilled(pos, pos + size with { X = accentWidth }, ImGui.GetColorU32(Theme_Colors.Accent));
        }
        else if (hovered)
        {
            drawList.AddRectFilled(pos, pos + size, ImGui.GetColorU32(ImGuiCol.HeaderHovered), rounding);
        }

        // Icon, centered in the 24px spot after the accent bar
        var iconSlot = 24f * scale;
        using (ImRaii.PushFont(UiBuilder.IconFont))
        {
            var icon = tab.Icon.ToIconString();
            var iconSize = ImGui.CalcTextSize(icon);
            drawList.AddText(pos + new Vector2(accentWidth + (iconSlot - iconSize.X) * 0.5f, (size.Y - iconSize.Y) * 0.5f), textColor, icon);
        }

        // Label
        drawList.AddText(pos + new Vector2(accentWidth + iconSlot + 4f * scale, (size.Y - ImGui.GetTextLineHeight()) * 0.5f), textColor, tab.Label);

        if (hovered && tab.HoverHint.Length > 0)
            ImGui.SetTooltip(tab.HoverHint);

        return clicked;
    }

    #endregion

    // Square icon button. Used for the tabs when it's collapsed + the footer
    private bool IconTabButton(FontAwesomeIcon icon, string label, string hint, bool isSelected)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var ice = Theme_Colors.UseIceTheme;
        var style = ImGui.GetStyle();

        // Sliding box is already drawing the fill/border if it's the one showing the selection
        var paintSelected = isSelected && !_indicatorOwnsSelection;

        var side = GetIconButtonSide(icon);
        var size = new Vector2(side, side);

        using var spacing = ImRaii.PushStyle(ImGuiStyleVar.ItemSpacing,
            new Vector2(style.ItemSpacing.X, (IceUi.Config.Compact_Ui ? 2f : 4f) * scale));

        // Centering the button in the sidebar (just making sure it doesn't go past the left edge)
        ImGui.SetCursorPosX(ImGui.GetCursorPosX() + MathF.Max(0f, (ImGui.GetContentRegionAvail().X - side) * 0.5f));

        var pos = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton($"##tab_{label}", size);
        var hovered = ImGui.IsItemHovered();
        var active = ImGui.IsItemActive();

        var drawList = ImGui.GetWindowDrawList();
        var rounding = style.FrameRounding;
        var accent = Theme_Colors.Accent;

        // Background
        Vector4? fill = active ? (ice ? Theme_Colors.ButtonActive : style.Colors[(int)ImGuiCol.ButtonActive])
            : hovered ? (ice ? Theme_Colors.HeaderBg : style.Colors[(int)ImGuiCol.ButtonHovered])
            : paintSelected ? CompactSelectedFill
            : null;
        if (fill is { } color)
            drawList.AddRectFilled(pos, pos + size, ImGui.GetColorU32(color), rounding);

        if (paintSelected)
            drawList.AddRect(pos, pos + size, ImGui.GetColorU32(accent), rounding, ImDrawFlags.None, 1.5f);

        // Icon
        var baseColor = !hovered ? ImGuiColors.DalamudGrey
            : ice ? Theme_Colors.FrostWhite
            : style.Colors[(int)ImGuiCol.Text];

        // How lit up the icon should be. While the box is moving: 0 = nowhere near it, 1 = it's right on top of this button
        var lit = isSelected ? 1f : 0f;
        if (_indicatorOwnsSelection)
        {
            var top = MathF.Max(pos.Y, _indScreenMin.Y);
            var bottom = MathF.Min(pos.Y + side, _indScreenMax.Y);
            lit = Math.Clamp((bottom - top) / side, 0f, 1f) * _indAlpha;
        }

        using (ImRaii.PushFont(UiBuilder.IconFont))
        {
            var text = icon.ToIconString();
            drawList.AddText(pos + (size - ImGui.CalcTextSize(text)) * 0.5f, ImGui.GetColorU32(Vector4.Lerp(baseColor, accent, lit)), text);
        }

        // Label goes first, then the hover hint under it (if the tab has one)
        if (hovered)
            ImGui.SetTooltip(hint.Length == 0 ? label : $"{label}\n{hint}");

        return clicked;
    }
}
