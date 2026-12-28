using ChillCore.Services;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.Game.Control;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using Lumina.Excel;
using Lumina.Excel.Sheets;
using CSPlayerState = FFXIVClientStructs.FFXIV.Client.Game.UI.PlayerState;

namespace ChillCore.GameHelpers;

// Ported over from https://github.com/NightmareXIV/ECommons
// Ideally... this will contain all the player utility things that I want
// While also being able to control what's from what
// I might honestly not use everything here but. It's here in case I do

public static unsafe class Player
{
    public static IPlayerCharacter? Object => Svc.Objects.LocalPlayer;
    public static Character* Character => (Character*)(Object?.Address ?? nint.Zero);
    public static GameObject* GameObject => (GameObject*)(Object?.Address ?? nint.Zero);

    public static bool Available => GameObjectManager.Instance()->Objects.IndexSorted[0].Value != null;
    public static bool Interactable => Object?.IsTargetable ?? false;
    public static string? Name => Object?.Name.ToString();
    public static ulong CID => Svc.PlayerState.ContentId;

    /// <remarks>This is your actual level, so NOT the synced one</remarks>
    public static int Level => Object?.Level ?? 0;
    /// <remarks>This is your actual level, so NOT the synced one</remarks>
    public static int GetLevel(Job job) => Svc.PlayerState.GetClassJobLevel(job.GetGameData().Value);
    /// <summary>Highest level that your account can get to (so whichever expansion you own)</summary>
    public static int MaxLevel => CSPlayerState.Instance()->MaxLevel;

    public static RowRef<World> HomeWorld => Object?.HomeWorld ?? default;
    public static RowRef<World> CurrentWorld => Object?.CurrentWorld ?? default;
    public static RowRef<TerritoryType> Territory => new(Svc.Data.Excel, Svc.ClientState.TerritoryType);
    public static RowRef<ClassJob> ClassJob => Object?.ClassJob ?? default;
    public static Job Job => (Job)ClassJob.RowId;

    public static bool IsInDuty => GameMain.Instance()->CurrentContentFinderConditionId != 0;

    public static Vector3 Position => Object?.Position ?? default;
    public static float Rotation => Object?.Rotation ?? default;
    public static bool IsMoving => Available && (AgentMap.Instance()->IsPlayerMoving || IsJumping);
    public static bool IsJumping => Available && (Svc.Condition[ConditionFlag.Jumping] || Svc.Condition[ConditionFlag.Jumping61] || Character->IsJumping());
    public static bool Mounted => Svc.Condition[ConditionFlag.Mounted];
    public static bool Mounting => Svc.Condition[ConditionFlag.MountOrOrnamentTransition];

    /// <summary>If you're allowed to mount here, and you have at least one mount</summary>
    public static bool CanMount => Territory.ValueNullable?.Mount == true && CSPlayerState.Instance()->NumOwnedMounts > 0;

    /// <summary>If you can fly right now (you're on a mount, and the zone has flying unlocked)</summary>
    public static bool CanFly => Control.CanFly;

    public static float AnimationLock => ActionManager.Instance()->AnimationLock;
    public static bool IsAnimationLocked => AnimationLock > 0;
    public static bool IsCasting => Object?.IsCasting ?? false;
    public static bool IsDead => Svc.Condition[ConditionFlag.Unconscious];

    /// <summary>Doing literally anything (occupied, casting, moving, in combat, zoning, etc.)</summary>
    public static bool IsBusy
        => GenericHelpers.IsOccupied()
        || IsCasting
        || IsMoving
        || IsAnimationLocked
        || Svc.Condition[ConditionFlag.InCombat]
        || GameMain.Instance()->TerritoryLoadState != 2;

    public static float DistanceTo(Vector3 other) => Vector3.Distance(Position, other);
    public static float DistanceTo(Vector2 other) => Vector2.Distance(new Vector2(Position.X, Position.Z), other);
    public static float DistanceTo(IGameObject other) => Vector3.Distance(Position, other.Position);
}
