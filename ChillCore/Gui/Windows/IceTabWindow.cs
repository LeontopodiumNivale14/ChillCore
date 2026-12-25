using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using System.Collections.Generic;

namespace ChillCore.Gui.Windows;

/// <summary>
/// The main window I use. Sidebar on the left, whatever tab you have selected on the right. Does the theme, compact modes, animations and footer for you <br></br>
/// All you need to do is list your tabs, and tell it where the selected one gets saved:
/// <code>
/// internal class Window_Main : IceTabWindow&lt;WindowSelection&gt;
/// {
///     public Window_Main() : base("My Plugin ###MyPluginMain")
///     {
///         Tabs[WindowSelection.Info] = new() { Icon = FontAwesomeIcon.Book, Label = "Info", Draw = Info_Tab.Draw };
///         SetFooterTab(WindowSelection.Settings, new() { Icon = FontAwesomeIcon.Cogs, Label = "Settings", Draw = Settings.Draw });
///     }
///
///     protected override WindowSelection SelectedTab { get => C.SelectedTab; set => C.SelectedTab = value; }
///     protected override void DrawSidebarHeader(bool compact) => DrawPluginIcon("MyPlugin.images.icon.png", 0.35f, compact);
/// }
/// </code>
/// Swapping tabs saves through <see cref="IceUi.Save"/>. You still need to add the window to your own WindowSystem though
/// </summary>
/// <typeparam name="TTab">The enum you're using for your tabs</typeparam>
public abstract partial class IceTabWindow<TTab> : Window where TTab : struct, Enum
{
    /// <summary>All the tabs in the sidebar. Shows up in the same order that you add them</summary>
    protected Dictionary<TTab, IceTab> Tabs { get; } = [];

    /// <summary>Which tab is currently open. Point this at your config so it remembers it</summary>
    protected abstract TTab SelectedTab { get; set; }

    private (TTab Id, IceTab Tab)? _footerTab;
    private IDisposable? _chrome;

    protected IceTabWindow(string name, ImGuiWindowFlags flags = ImGuiWindowFlags.None) : base(name, flags)
    {
        SizeConstraints = new()
        {
            MinimumSize = new Vector2(400, 300),
        };
    }

    /// <summary>Tab that's stuck to the bottom of the sidebar, next to the collapse button. Usually settings</summary>
    protected void SetFooterTab(TTab id, IceTab tab) => _footerTab = (id, tab);

    /// <summary>Top of the sidebar. Plugin icon, progress bars, whatever you want really. See <see cref="DrawPluginIcon"/></summary>
    protected virtual void DrawSidebarHeader(bool compact) { }

    /// <summary>Adds a button to the title bar that opens up a link (Ko-fi, Discord...)</summary>
    protected void AddTitleBarLink(FontAwesomeIcon icon, string tooltip, string url)
        => TitleBarButtons.Add(new()
        {
            Icon = icon,
            IconOffset = new(1, 1),
            ShowTooltip = () => ImGui.SetTooltip(tooltip),
            Click = _ => GenericHelpers.ShellStart(url),
        });

    /// <summary>Opens the window to a specific tab, ex: for a "/plugin settings" command</summary>
    public void OpenTab(TTab tab)
    {
        SelectTab(tab);
        IsOpen = true;
    }

    // Begin() is what reads the window colors (title bar, background, border), so these have to go around it and not in Draw
    // If you override these, make sure to call base
    public override void PreDraw() => _chrome = Theme_Colors.PushIceWindowChrome();

    public override void PostDraw()
    {
        _chrome?.Dispose();
        _chrome = null;
    }

    public override void Draw()
    {
        using var theme = Theme_Colors.PushIceTheme();

        DrawSidebar();
        ImGui.SameLine();
        DrawContent();
    }

    private void SelectTab(TTab tab)
    {
        SelectedTab = tab;
        IceUi.Save();
    }

    private bool IsSelected(TTab tab) => EqualityComparer<TTab>.Default.Equals(SelectedTab, tab);

    private void DrawContent()
    {
        var selected = SelectedTab;

        IceTab? tab;
        if (_footerTab is { } footer && IsSelected(footer.Id))
            tab = footer.Tab;
        else if (!Tabs.TryGetValue(selected, out tab))
        {
            // The tab that was saved doesn't exist anymore (or doesn't exist yet)
            ImGui.TextUnformatted($"Can't find the tab: {selected}");
            return;
        }

        var progress = GetTransitionProgress(selected);
        var animating = progress < 1f;

        if (animating && IceUi.Config.Animations_Slide)
            ImGui.SetCursorPosX(ImGui.GetCursorPosX() + (1f - progress) * TransitionSlidePx * ImGuiHelpers.GlobalScale);

        using var alpha = ImRaii.PushStyle(ImGuiStyleVar.Alpha, ImGui.GetStyle().Alpha * progress, animating);
        tab.Draw();
    }
}
