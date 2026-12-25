using Dalamud.Interface.Utility.Raii;
using System.Collections.Generic;

namespace ChillCore.Gui.Settings;

/// <summary>
/// Settings page w/ a search bar, and everything grouped by category. Make one of these, keep it, then call Draw() in your settings tab <br></br>
/// Add <see cref="IceUiSettings.All"/> to the list if you want all the theme / sidebar / animation options
/// </summary>
public sealed class SettingsPanel(IEnumerable<SettingEntry> entries, string id = "ChillCore Settings")
{
    private readonly List<SettingEntry> _all = entries.ToList();
    private List<SettingEntry> _shown = [];
    private string _query = string.Empty;
    private bool _dirty = true;

    public void Draw()
    {
        using var bg = Theme_Colors.PushChildBg();
        using var child = ImRaii.Child(id, ImGui.GetContentRegionAvail(), true);
        if (!child.Success)
            return;

        DrawSearchBar();
        ImGui.Separator();
        ImGui.Spacing();

        if (_dirty)
            Refilter();

        if (_shown.Count == 0)
        {
            ImGui.TextDisabled($"No settings match \"{_query}\".");
            return;
        }

        foreach (var group in _shown.GroupBy(x => x.Category))
        {
            if (!ImGui.CollapsingHeader(group.Key, ImGuiTreeNodeFlags.DefaultOpen))
                continue;

            using (ImRaii.PushIndent())
            {
                foreach (var entry in group)
                    entry.Draw();
            }
            ImGui.Spacing();
        }
    }

    private void DrawSearchBar()
    {
        var hasQuery = _query.Length > 0;

        // Need to leave some room for the clear button, otherwise it gets shoved outside of the window
        var style = ImGui.GetStyle();
        var clearWidth = ImGui.CalcTextSize("Clear").X + style.FramePadding.X * 2f + style.ItemSpacing.X;
        ImGui.SetNextItemWidth(hasQuery ? -clearWidth : -1);
        if (ImGui.InputTextWithHint("##settings-search", "Search settings...", ref _query, 128))
            _dirty = true;

        if (!hasQuery)
            return;

        ImGui.SameLine();
        if (ImGui.Button("Clear"))
        {
            _query = string.Empty;
            _dirty = true;
        }
    }

    private void Refilter()
    {
        var needle = _query.Trim().ToLowerInvariant();
        _shown = needle.Length == 0
            ? _all
            : _all.Where(x => x.SearchHaystack.Contains(needle, StringComparison.Ordinal)).ToList();
        _dirty = false;
    }
}
