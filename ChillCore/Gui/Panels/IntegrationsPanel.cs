using ChillCore.Logging;
using ChillCore.Reflection;
using ChillCore.Services;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ChillCore.Gui.Panels;

public enum DependencyState
{
    NotInstalled,
    Disabled,
    NeedsUpdate,
    Ready,
}

/// <summary>Another plugin that yours works with</summary>
/// <param name="Setup">Extra line under the description, in case there's something they need to set up</param>
/// <param name="Probe">In case you need your own check for it, ex: saying NeedsUpdate if an IPC is missing. Otherwise it just checks if it's installed/enabled</param>
/// <param name="BusyLabel">Shows up next to "Connected" while the plugin is doing something. Return null if there's nothing to show</param>
public sealed record PluginDependency(
    string Name,
    string InternalName,
    string RepoUrl,
    string UsedFor,
    bool Optional = false,
    string? Setup = null,
    Func<DependencyState>? Probe = null,
    Func<string?>? BusyLabel = null)
{
    public DependencyState GetState()
    {
        if (Probe != null)
            return Probe();

        var found = Svc.PluginInterface.InstalledPlugins.Where(x => x.InternalName == InternalName).ToList();
        return found.Any(x => x.IsLoaded) ? DependencyState.Ready
            : found.Count > 0 ? DependencyState.Disabled
            : DependencyState.NotInstalled;
    }
}

public static class PluginInstaller
{
    private static readonly ConcurrentDictionary<string, byte> Installing = new();
    private static readonly ConcurrentDictionary<string, string> Errors = new();

    public static bool IsInstalling(PluginDependency dep) => Installing.ContainsKey(dep.InternalName);

    public static string? GetError(PluginDependency dep) => Errors.GetValueOrDefault(dep.InternalName);

    /// <summary>Adds the repo if they don't have it, then installs the plugin. ONLY call this from a button that the user pressed</summary>
    public static void Install(PluginDependency dep)
    {
        if (!Installing.TryAdd(dep.InternalName, 0))
            return;

        Errors.TryRemove(dep.InternalName, out _);
        _ = InstallAsync(dep);
    }

    private static async Task InstallAsync(PluginDependency dep)
    {
        try
        {
            if (!DalamudReflector.HasRepo(dep.RepoUrl))
            {
                DalamudReflector.AddRepo(dep.RepoUrl, true);
                DalamudReflector.SaveDalamudConfig();
            }

            // AddPlugin already logs what went wrong, and gives back false instead of throwing
            if (!await DalamudReflector.AddPlugin(dep.RepoUrl, dep.InternalName))
                Errors[dep.InternalName] = "see /xllog for details";
            DalamudReflector.SaveDalamudConfig();
        }
        catch (Exception e)
        {
            IceLog.Error($"Failed to install {dep.Name}:\n{e}");
            Errors[dep.InternalName] = e.Message;
        }
        finally
        {
            Installing.TryRemove(dep.InternalName, out _);
        }
    }
}

/// <summary>Table of all the plugins that yours needs/likes, if they're good to go, and an install button for the missing ones</summary>
public static class IntegrationsPanel
{
    private static readonly Vector4 OkColor = new(0.35f, 0.80f, 0.40f, 1f);
    private static readonly Vector4 WarnColor = new(0.95f, 0.70f, 0.25f, 1f);
    private static readonly Vector4 MutedColor = new(0.60f, 0.60f, 0.65f, 1f);
    private static readonly Vector4 HeaderColor = new(0.75f, 0.75f, 0.85f, 1f);
    private static readonly Vector4 ErrorColor = new(0.90f, 0.35f, 0.35f, 1f);

    // No reason to be checking every plugin on every single frame, twice a second is plenty
    private const long CacheLifetimeMs = 500;
    private static long _cacheTime;
    private static readonly Dictionary<string, DependencyState> StateCache = [];

    public static void Draw(IReadOnlyList<PluginDependency> dependencies)
    {
        if (Environment.TickCount64 - _cacheTime > CacheLifetimeMs)
        {
            _cacheTime = Environment.TickCount64;
            StateCache.Clear();
        }

        DrawSection("Required", dependencies.Where(d => !d.Optional).ToList(), showInstallAll: true);
        DrawSection("Optional helpers", dependencies.Where(d => d.Optional).ToList(), showInstallAll: false);
    }

    private static void DrawSection(string title, List<PluginDependency> items, bool showInstallAll)
    {
        if (items.Count == 0)
            return;

        IceGui.Text(HeaderColor, title);

        if (showInstallAll)
        {
            var missing = items.Where(d => GetState(d) == DependencyState.NotInstalled).ToList();
            if (missing.Count > 0)
            {
                ImGui.SameLine();
                if (ImGui.SmallButton($"Install all missing ({missing.Count})##{title}"))
                    missing.ForEach(PluginInstaller.Install);
            }
        }

        ImGui.Spacing();
        DrawTable(title, items);
        ImGui.Spacing();
    }

    private static void DrawTable(string id, List<PluginDependency> items)
    {
        using var table = ImRaii.Table($"Integrations##{id}", 4, ImGuiTableFlags.RowBg | ImGuiTableFlags.BordersInnerV);
        if (!table)
            return;

        var scale = ImGuiHelpers.GlobalScale;
        ImGui.TableSetupColumn("Plugin", ImGuiTableColumnFlags.WidthFixed, 120 * scale);
        ImGui.TableSetupColumn("Status", ImGuiTableColumnFlags.WidthFixed, 140 * scale);
        ImGui.TableSetupColumn("Used for", ImGuiTableColumnFlags.WidthStretch);
        ImGui.TableSetupColumn("Action", ImGuiTableColumnFlags.WidthFixed, 90 * scale);

        foreach (var dep in items)
        {
            ImGui.TableNextRow();

            ImGui.TableNextColumn();
            IceGui.Table_VertCenterText(dep.Name);

            ImGui.TableNextColumn();
            DrawStatus(dep);

            ImGui.TableNextColumn();
            DrawDescription(dep);

            ImGui.TableNextColumn();
            DrawAction(dep);
        }
    }

    private static void DrawStatus(PluginDependency dep)
    {
        var (label, color, tooltip) = GetState(dep) switch
        {
            DependencyState.NotInstalled => ("Not installed", dep.Optional ? MutedColor : WarnColor, $"{dep.Name} is not installed."),
            DependencyState.Disabled => ("Disabled", WarnColor, $"{dep.Name} is installed but not enabled."),
            DependencyState.NeedsUpdate => ("Needs update", WarnColor, $"{dep.Name} is loaded, but this build doesn't have the IPC we use yet."),
            _ => (dep.BusyLabel?.Invoke() is { } busy ? $"Connected · {busy}" : "Connected", OkColor, $"{dep.Name} connected."),
        };

        IceGui.Chip(label, color);
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip(tooltip);
    }

    private static void DrawDescription(PluginDependency dep)
    {
        using (ImRaii.PushColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.TextDisabled)))
        {
            ImGui.TextWrapped(dep.UsedFor);
            if (dep.Setup != null)
                ImGui.TextWrapped(dep.Setup);
        }

        if (PluginInstaller.GetError(dep) is { } error)
        {
            using (ImRaii.PushColor(ImGuiCol.Text, ErrorColor))
                ImGui.TextWrapped($"Install failed: {error}");
        }
    }

    private static void DrawAction(PluginDependency dep)
    {
        if (GetState(dep) != DependencyState.NotInstalled)
            return;

        var installing = PluginInstaller.IsInstalling(dep);
        using (ImRaii.Disabled(installing))
        {
            if (ImGui.Button($"{(installing ? "Installing..." : "Install")}##{dep.InternalName}"))
                PluginInstaller.Install(dep);
        }
    }

    private static DependencyState GetState(PluginDependency dep)
    {
        if (StateCache.TryGetValue(dep.InternalName, out var cached))
            return cached;

        return StateCache[dep.InternalName] = dep.GetState();
    }
}
