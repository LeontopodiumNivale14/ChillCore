using ChillCore.Services;
using Dalamud.Game.Command;
using System.Collections.Generic;

namespace ChillCore.Commands;

/// <summary>Adds your slash commands, then gets rid of all of them on <see cref="ChillCoreMain.Dispose"/></summary>
public static class IceCmd
{
    private static readonly List<string> RegisteredCommands = [];

    public static void Add(string command, IReadOnlyCommandInfo.HandlerDelegate action, string? helpMessage = null, int displayOrder = -1)
    {
        Svc.Commands.AddHandler(command, new CommandInfo(action)
        {
            HelpMessage = helpMessage ?? "",
            ShowInHelp = helpMessage != null,
            DisplayOrder = displayOrder,
        });
        RegisteredCommands.Add(command);
    }

    public static void RemoveAll()
    {
        foreach (var command in RegisteredCommands)
            GenericHelpers.Safe(() => Svc.Commands.RemoveHandler(command));
        RegisteredCommands.Clear();
    }
}
