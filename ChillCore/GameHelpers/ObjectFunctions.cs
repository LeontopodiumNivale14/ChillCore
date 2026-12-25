using ChillCore.Hooks;
using ChillCore.Services;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Objects.SubKinds;
using CSGameObject = FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject;
using CSEventObject = FFXIVClientStructs.FFXIV.Client.Game.Object.EventObject;

namespace ChillCore.GameHelpers;

// Ported subset of ECommons' ObjectFunctions (MIT, NightmareXIV).
// Only looks for the nameplate color sig the first time it's used, so you don't need to do anything special in Init for it

/// <summary>All the kinds of nameplate colors. Same values that ECommons has</summary>
public enum NameplateKind
{
    PlayerCharacterSelf = 1,
    InDutyPartyMember = 2,
    InDutyPCNotInParty = 3,
    EnemyMalestromPVPPC = 4,
    EnemyAdderPVPPC = 5,
    EnemyFlamesPVPPC = 6,
    HostileNotEngaged = 7,
    Dead = 8,
    HostileEngagedSelfDamaged = 9,
    HostileEngagedOther = 10,
    HostileEngagedSelfUndamaged = 11,
    FriendlyBattleNPC = 12,
    PlayerCharacterChocobo = 15,
    OtherPlayerCharacterChocobo = 17,
    OtherAlliancePlayerCharacter = 20,
    AnyPlayerCharacterDead = 21,
    OutOfDutyandPartyPC = 22,
    InDutyPCInPartyTank = 27,
    InDutyPCInPartyHealer = 28,
    InDutyPCInPartyDPS = 29,
}

public static unsafe class ObjectFunctions
{
    private delegate byte GetNameplateColorDelegate(nint ptr);
    private static GetNameplateColorDelegate? GetNameplateColorNative;
    private const string GetNameplateColorSig = "48 89 5C 24 ?? 48 89 6C 24 ?? 48 89 74 24 ?? 57 48 83 EC 20 48 8B 35 ?? ?? ?? ?? 48 8B F9";

    public static CSGameObject* Struct(this IGameObject o) => (CSGameObject*)o.Address;
    public static CSEventObject* Struct(this IEventObj o) => (CSEventObject*)o.Address;

    /// <summary>The raw nameplate color from the game. Check <see cref="NameplateKind"/> for what they are</summary>
    public static NameplateKind GetNameplateKind(this IGameObject o)
    {
        GetNameplateColorNative ??= IceDelegate.Get<GetNameplateColorDelegate>(GetNameplateColorSig);
        return (NameplateKind)GetNameplateColorNative(o.Address);
    }

    /// <summary>If you can attack it or not (yellow/red/orange/purple nameplate, or an enemy in PvP)</summary>
    public static bool IsHostile(this IGameObject o)
        => o.GetNameplateKind() is NameplateKind.EnemyMalestromPVPPC or NameplateKind.EnemyAdderPVPPC or NameplateKind.EnemyFlamesPVPPC
            or NameplateKind.HostileNotEngaged or NameplateKind.HostileEngagedSelfDamaged
            or NameplateKind.HostileEngagedOther or NameplateKind.HostileEngagedSelfUndamaged;

    /// <summary>How many hostile things are within <paramref name="radius"/> of <paramref name="point"/></summary>
    public static int GetAttackableEnemyCountAroundPoint(Vector3 point, float radius)
        => Svc.Objects.Count(o => o is IBattleNpc && o.IsTargetable && Vector3.Distance(point, o.Position) <= radius && o.IsHostile());
}
