using ChillCore.GameHelpers;
using ChillCore.Services;
using ChillCore.Throttlers;
using Dalamud.Game.ClientState.Objects.Types;
using FFXIVClientStructs.FFXIV.Client.Game.Control;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;

namespace ChillCore.Automation;

// Ported from ECommons' NeoTasks (MIT, NightmareXIV).
// Tasks that are already made, just need to throw them in a TaskManager. Ex: tm.EnqueueTask(CommonTasks.WaitForNotOccupied());

public static unsafe class CommonTasks
{
    /// <summary>Targets the object, then uses /automove to walk to it until you're within <paramref name="distance"/></summary>
    public static TaskManagerTask ApproachObjectViaAutomove(Func<IGameObject?> getObjectFunc, float distance = 4f, TaskManagerConfiguration? configuration = null)
    {
        return new(() =>
        {
            var obj = getObjectFunc();
            if (obj == null || !Player.Interactable) return false;
            if (AgentMap.Instance()->IsPlayerMoving)
            {
                if (Player.DistanceTo(obj) < distance && IceThrottler.Throttle("CommonTasks.AutomoveOff", 200))
                    Chat.ExecuteCommand("/automove off");
                return false;
            }
            if (Player.DistanceTo(obj) < distance)
                return true;
            if (obj.IsTarget())
            {
                if (IceThrottler.Throttle("CommonTasks.Lockon"))
                {
                    Chat.ExecuteCommand("/lockon on");
                    Chat.ExecuteCommand("/automove on");
                }
            }
            else if (obj.IsTargetable && IceThrottler.Throttle("CommonTasks.SetTarget", 200))
            {
                Svc.Targets.Target = obj;
            }
            return false;
        }, $"ApproachObjectViaAutomove({distance})", configuration);
    }

    /// <summary>Targets the object, then interacts with it (just once)</summary>
    public static TaskManagerTask InteractWithObject(Func<IGameObject?> getObjectFunc, bool checkLos = false, TaskManagerConfiguration? configuration = null)
    {
        return new(() =>
        {
            var obj = getObjectFunc();
            if (obj == null || !obj.IsTargetable || Player.IsAnimationLocked || !Player.Interactable) return false;
            if (obj.IsTarget())
            {
                if (IceThrottler.Throttle("CommonTasks.Interact"))
                {
                    TargetSystem.Instance()->InteractWithObject(obj.Struct(), checkLos);
                    return true;
                }
            }
            else if (IceThrottler.Throttle("CommonTasks.SetTarget", 200))
            {
                Svc.Targets.Target = obj;
            }
            return false;
        }, $"InteractWithObject({checkLos})", configuration);
    }

    /// <summary>Waits until all the loading screens are done and you can actually do things. Gives up after 10 minutes</summary>
    public static TaskManagerTask WaitForScreenAndPlayer(TaskManagerConfiguration? configuration = null)
        => new(() => Player.Interactable && !Player.IsAnimationLocked && GenericHelpers.IsScreenReady(),
            "WaitForScreenAndPlayer",
            new TaskManagerConfiguration(timeLimitMS: (int)TimeSpan.FromMinutes(10).TotalMilliseconds).With(configuration));

    /// <summary>Same as <see cref="WaitForScreenAndPlayer"/>, but also waits for <see cref="GenericHelpers.IsOccupied"/> to be done</summary>
    public static TaskManagerTask WaitForNotOccupied(TaskManagerConfiguration? configuration = null)
        => new(() => !GenericHelpers.IsOccupied() && Player.Interactable && !Player.IsAnimationLocked && GenericHelpers.IsScreenReady(),
            "WaitForNotOccupied",
            new TaskManagerConfiguration(timeLimitMS: (int)TimeSpan.FromMinutes(10).TotalMilliseconds).With(configuration));
}
