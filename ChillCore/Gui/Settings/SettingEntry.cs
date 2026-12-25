namespace ChillCore.Gui.Settings;

/// <summary>One row on the <see cref="SettingsPanel"/> that you can search for</summary>
public sealed class SettingEntry
{
    public required string Label { get; init; }
    /// <summary>Anything with the same category goes under the same header</summary>
    public required string Category { get; init; }
    /// <summary>Extra words that should make this pop up in the search</summary>
    public string[] Keywords { get; init; } = [];
    public required Action Draw { get; init; }

    // Only making this lowercase once, that way it's not redoing it every time you search
    internal string SearchHaystack => _haystack ??= string.Join(' ', [Label, Category, .. Keywords]).ToLowerInvariant();
    private string? _haystack;

    /// <summary>
    /// For settings that aren't always there, like the ones tied to the character you're logged into <br></br>
    /// If <paramref name="getContext"/> is null, then it just shows a greyed out line instead
    /// </summary>
    public static SettingEntry For<T>(string label, string category, Func<T?> getContext, Action<T> draw, string[]? keywords = null, string missingText = "log in to a character to edit") where T : class
        => new()
        {
            Label = label,
            Category = category,
            Keywords = keywords ?? [],
            Draw = () =>
            {
                if (getContext() is { } context)
                    draw(context);
                else
                    ImGui.TextDisabled($"{label} ({missingText})");
            },
        };

    /// <summary>Just a basic checkbox. Make sure <paramref name="set"/> also saves your config</summary>
    public static SettingEntry Checkbox(string label, string category, Func<bool> get, Action<bool> set, string? tooltip = null, string[]? keywords = null)
        => new()
        {
            Label = label,
            Category = category,
            Keywords = keywords ?? [],
            Draw = () =>
            {
                var value = get();
                if (ImGui.Checkbox(label, ref value))
                    set(value);
                if (tooltip != null && ImGui.IsItemHovered())
                    ImGui.SetTooltip(tooltip);
            },
        };
}
