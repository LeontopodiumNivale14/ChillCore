using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using System.Collections.Generic;

namespace ChillCore.Gui.Settings;

/// <summary>A couple of settings that belong together, with a small header above them</summary>
public sealed class SettingsGroup(string name, params SettingEntry[] entries)
{
    public string Name => name;
    public IReadOnlyList<SettingEntry> Entries => entries;
}

/// <summary>One page in the list on the left. Pages with the same <paramref name="section"/> (right after each other) go under the same header there <br></br>
/// If it only has one group, then that one needs the full <c>new SettingsGroup(...)</c>. C# thinks that you mean the list otherwise</summary>
public sealed class SettingsPage(string section, string name, params SettingsGroup[] groups)
{
    public string Section => section;
    public string Name => name;
    public IReadOnlyList<SettingsGroup> Groups => groups;

    /// <summary>Goes at the top of the page, for things like picking which character it's for</summary>
    public Action? Top { get; init; }

    /// <summary>Just the settings without the page around it, for popups. The descriptions are tooltips here</summary>
    public void DrawCompact()
    {
        using var pageId = ImRaii.PushId(name);
        for (var g = 0; g < groups.Length; g++)
        {
            if (!groups[g].Entries.Any(x => x.Visible))
                continue;

            if (g > 0)
                ImGui.Spacing();
            Theme_Colors.HeaderText(groups[g].Name);

            using var groupId = ImRaii.PushId(g);
            for (var i = 0; i < groups[g].Entries.Count; i++)
            {
                var entry = groups[g].Entries[i];
                if (!entry.Visible)
                    continue;

                using var entryId = ImRaii.PushId(i);
                using var indent = ImRaii.PushIndent(SettingsPages.SubIndent * ImGuiHelpers.GlobalScale, false, entry.Indented);
                using (ImRaii.Group())
                    SettingsPages.DrawControl(entry);
                if (entry.Description.Length > 0 && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
                    ImGui.SetTooltip(entry.Description);
            }
        }
    }
}

/// <summary>Another tab of your plugin that the search should point to, for settings that don't live on the settings page</summary>
/// <param name="Name">What the tab is called</param>
/// <param name="Words">The things you can find on there. The ones that match get listed</param>
/// <param name="Open">Goes to that tab</param>
public sealed record SettingsLink(string Name, string[] Words, Action Open);

/// <summary>
/// Settings with a list of pages on the left and the page itself on the right. Make one of these, keep it, then call Draw() in your settings tab <br></br>
/// Searching keeps the pages how they are: it highlights what it found, greys out the rest, and shows how many there are on every page
/// <code>
/// new SettingsPages([
///     IceUiSettings.Page(),
///     new("Travel", "Mounts",
///         new("When to use it",
///             SettingEntry.Toggle("Use a mount", () => C.UseMount, v => { C.UseMount = v; C.Save(); }),
///             SettingEntry.SliderInt("From how far", () => C.MountRange, v => { C.MountRange = v; C.SaveDebounced(); }, 0, 50).Under(() => C.UseMount))),
/// ]);
/// </code>
/// </summary>
public sealed class SettingsPages(IEnumerable<SettingsPage> pages, IEnumerable<SettingsLink>? links = null, string id = "ChillCore SettingsPages")
{
    // ---- Sizes, all before ui scaling ----
    internal const float SubIndent = 26f;
    private const float ListWidth = 185f;
    private const float ControlsWidth = 350f;
    private const float MinDescription = 150f;
    private const float DimAlpha = 0.45f;

    private static readonly Vector4 HitColor = new(0.91f, 0.76f, 0.35f, 1f);

    private readonly List<SettingsPage> _pages = pages.ToList();
    private readonly List<SettingsLink> _links = links?.ToList() ?? [];
    private readonly HashSet<SettingEntry> _hits = [];
    private string _query = "";
    private string[] _words = [];
    private int _selected;
    private bool _scrollToHit;

    /// <summary>Name of the page that's open</summary>
    public string Selected => _pages.Count == 0 ? "" : _pages[_selected].Name;

    /// <summary>Gets called when you swap to another page, in case you want to save it</summary>
    public Action<string>? OnSelected { get; init; }

    /// <summary>Goes to a page by its name. Also clears the search, so it doesn't show up greyed out</summary>
    public void Open(string name)
    {
        var index = _pages.FindIndex(x => x.Name == name);
        if (index < 0)
            return;

        SetQuery("");
        Select(index);
    }

    public void Draw()
    {
        if (_pages.Count == 0)
            return;

        using var bg = Theme_Colors.PushChildBg();
        var avail = ImGui.GetContentRegionAvail();
        var listWidth = MathF.Min(ListWidth * ImGuiHelpers.GlobalScale, avail.X * 0.4f);

        using (var list = ImRaii.Child($"{id}##list", new Vector2(listWidth, avail.Y), true))
        {
            if (list.Success)
                DrawList();
        }

        ImGui.SameLine();

        // Every page gets its own child, that way they all remember how far you've scrolled
        var page = _pages[_selected];
        using var child = ImRaii.Child($"{id}##{page.Name}", ImGui.GetContentRegionAvail(), true);
        if (child.Success)
            DrawPage(page);
    }

    private void Select(int index)
    {
        if (_selected == index)
            return;

        _selected = index;
        _scrollToHit = _words.Length > 0;
        OnSelected?.Invoke(Selected);
    }

    #region Search

    private void SetQuery(string query)
    {
        _query = query;
        _words = query.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        _hits.Clear();
        if (_words.Length == 0)
            return;

        foreach (var page in _pages)
            foreach (var group in page.Groups)
            {
                var names = $"{page.Name} {group.Name} ".ToLowerInvariant();
                foreach (var entry in group.Entries)
                    if (Matches(names + entry.SearchHaystack))
                        _hits.Add(entry);
            }

        _scrollToHit = true;
        if (Hits(_pages[_selected]) > 0)
            return;

        // Nothing on the one that's open, so go to the page that has the most
        var best = Enumerable.Range(0, _pages.Count).MaxBy(x => Hits(_pages[x]));
        if (Hits(_pages[best]) > 0)
            Select(best);
    }

    private bool Matches(string text) => _words.All(x => text.Contains(x, StringComparison.Ordinal));

    private int Hits(SettingsPage page)
        => _hits.Count == 0 ? 0 : page.Groups.Sum(g => g.Entries.Count(x => _hits.Contains(x) && x.Visible));

    private void DrawSearchBar()
    {
        var hasQuery = _query.Length > 0;
        var style = ImGui.GetStyle();
        var clearWidth = ImGui.CalcTextSize("x").X + style.FramePadding.X * 2f + style.ItemSpacing.X;

        ImGui.SetNextItemWidth(hasQuery ? -clearWidth : -1);
        var query = _query;
        if (ImGui.InputTextWithHint("##settings-search", "Search settings...", ref query, 128))
            SetQuery(query);

        if (!hasQuery)
            return;

        ImGui.SameLine();
        if (ImGui.Button("x##clear-search"))
            SetQuery("");
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("Clear the search");
    }

    #endregion

    #region List on the left

    private void DrawList()
    {
        DrawSearchBar();
        ImGui.Spacing();

        // Only the list scrolls, the search stays where it is
        using var scroll = ImRaii.Child("##pages", ImGui.GetContentRegionAvail(), false);
        if (!scroll.Success)
            return;

        var scale = ImGuiHelpers.GlobalScale;
        var section = "";
        for (var i = 0; i < _pages.Count; i++)
        {
            var page = _pages[i];
            if (page.Section != section)
            {
                if (section.Length > 0)
                    ImGui.Spacing();
                section = page.Section;
                IceGui.Text(SoftText, section);
            }

            using var indent = ImRaii.PushIndent(10f * scale, false);
            var hits = Hits(page);
            using (ImRaii.PushStyle(ImGuiStyleVar.Alpha, ImGui.GetStyle().Alpha * DimAlpha, _words.Length > 0 && hits == 0))
            {
                if (ImGui.Selectable($"{page.Name}##{i}", i == _selected))
                    Select(i);
            }

            if (hits > 0)
                DrawBadge(hits.ToString());
        }

        DrawLinks();
    }

    // How many it found, on the right side of whatever was drawn last
    private static void DrawBadge(string text)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var size = ImGui.CalcTextSize(text) + new Vector2(10f * scale, 0f);
        var right = ImGui.GetWindowPos().X + ImGui.GetWindowContentRegionMax().X;
        var middle = (ImGui.GetItemRectMin().Y + ImGui.GetItemRectMax().Y) / 2f;
        var min = new Vector2(right - size.X - 2f * scale, middle - size.Y / 2f);

        var drawList = ImGui.GetWindowDrawList();
        drawList.AddRectFilled(min, min + size, ImGui.GetColorU32(HitColor), size.Y / 2f);
        drawList.AddText(min + new Vector2(5f * scale, 0f), ImGui.GetColorU32(new Vector4(0.08f, 0.09f, 0.12f, 1f)), text);
    }

    private void DrawLinks()
    {
        if (_words.Length == 0)
            return;

        var first = true;
        foreach (var link in _links)
        {
            var found = link.Words.Where(x => Matches($"{link.Name} {x}".ToLowerInvariant())).Take(3).ToList();
            if (found.Count == 0)
                continue;

            if (first)
            {
                ImGui.Spacing();
                ImGui.Separator();
                IceGui.Text(SoftText, "On other pages");
                first = false;
            }

            using var indent = ImRaii.PushIndent(10f * ImGuiHelpers.GlobalScale, false);
            if (ImGui.Selectable($"{link.Name}##link"))
                link.Open();
            using var wrap = ImRaii.TextWrapPos(0f);
            IceGui.Text(SoftText, string.Join(", ", found));
        }
    }

    #endregion

    #region The page itself

    private static Vector4 SoftText => Theme_Colors.UseIceTheme
        ? Theme_Colors.FrostWhite with { W = 0.65f }
        : ImGui.GetStyle().Colors[(int)ImGuiCol.TextDisabled];

    private void DrawPage(SettingsPage page)
    {
        var searching = _words.Length > 0;

        ImGui.AlignTextToFramePadding();
        Theme_Colors.HeaderText(page.Name);
        if (searching)
        {
            var total = _pages.Sum(Hits);
            ImGui.SameLine();
            IceGui.Text(SoftText, total == 0 ? "Nothing in the settings matches that" : $"{Hits(page)} here, {total} in all settings");
        }
        page.Top?.Invoke();

        for (var g = 0; g < page.Groups.Count; g++)
        {
            var group = page.Groups[g];
            if (!group.Entries.Any(x => x.Visible))
                continue;

            using var groupId = ImRaii.PushId(g);
            ImGui.Dummy(new Vector2(0, 4f * ImGuiHelpers.GlobalScale));
            using (ImRaii.PushStyle(ImGuiStyleVar.Alpha, ImGui.GetStyle().Alpha * DimAlpha, searching && !group.Entries.Any(_hits.Contains)))
                Theme_Colors.HeaderText(group.Name);
            ImGui.Separator();

            for (var i = 0; i < group.Entries.Count; i++)
            {
                if (!group.Entries[i].Visible)
                    continue;

                using var entryId = ImRaii.PushId(i);
                DrawRow(group.Entries[i], searching);
            }
        }

        _scrollToHit = false;
    }

    private void DrawRow(SettingEntry entry, bool searching)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var start = ImGui.GetCursorScreenPos();
        var width = ImGui.GetContentRegionAvail().X;
        var drawList = ImGui.GetWindowDrawList();
        var isHit = searching && _hits.Contains(entry);

        if (isHit && entry.RowHeight > 0)
        {
            var pad = new Vector2(3f, 1f) * scale;
            var end = start + new Vector2(width, entry.RowHeight);
            drawList.AddRectFilled(start - pad, end + pad, ImGui.GetColorU32(HitColor with { W = 0.13f }), 4f * scale);
            drawList.AddRect(start - pad, end + pad, ImGui.GetColorU32(HitColor with { W = 0.8f }), 4f * scale);
        }

        // Settings on the left, what they do on the right. If there's no room for both then it goes below it
        var controls = MathF.Min(ControlsWidth * scale, width);
        var hasRoom = width - controls >= MinDescription * scale;

        using (ImRaii.PushStyle(ImGuiStyleVar.Alpha, ImGui.GetStyle().Alpha * DimAlpha, searching && !isHit))
        using (ImRaii.Group())
        {
            if (entry.Indented)
            {
                var x = start.X + 10f * scale;
                drawList.AddLine(new Vector2(x, start.Y), new Vector2(x, start.Y + MathF.Max(entry.RowHeight, ImGui.GetFrameHeight())), ImGui.GetColorU32(SoftText with { W = 0.3f }), scale);
            }

            using (ImRaii.PushIndent(SubIndent * scale, false, entry.Indented))
            {
                SettingEntry.ControlsEnd = start.X + controls;
                using (ImRaii.Group())
                    DrawControl(entry);
                SettingEntry.ControlsEnd = 0;

                if (entry.Description.Length > 0)
                {
                    var column = start.X + controls + 14f * scale;
                    if (hasRoom && ImGui.GetItemRectMax().X < column)
                    {
                        ImGui.SameLine();
                        ImGui.SetCursorScreenPos(ImGui.GetCursorScreenPos() with { X = column });
                        ImGui.AlignTextToFramePadding();
                    }

                    using var wrap = ImRaii.TextWrapPos(0f);
                    IceGui.Text(SoftText, entry.Description);
                }
            }
        }

        entry.RowHeight = ImGui.GetItemRectSize().Y;
        if (isHit && _scrollToHit)
        {
            _scrollToHit = false;
            ImGui.SetScrollHereY(0.3f);
        }
    }

    internal static void DrawControl(SettingEntry entry)
    {
        if (entry.Front?.Invoke() == true)
            ImGui.SameLine();

        using (ImRaii.Disabled(!entry.Enabled))
            entry.Draw();
    }

    #endregion
}
