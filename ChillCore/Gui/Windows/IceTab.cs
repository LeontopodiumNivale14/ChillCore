namespace ChillCore.Gui.Windows;

/// <summary>A tab in the <see cref="IceTabWindow{TTab}"/> sidebar</summary>
public sealed class IceTab
{
    public required FontAwesomeIcon Icon { get; init; }
    public required string Label { get; init; }
    public required Action Draw { get; init; }
    /// <summary>Tooltip for the tab. Just leave it empty if you don't want one</summary>
    public string HoverHint { get; init; } = string.Empty;
}
