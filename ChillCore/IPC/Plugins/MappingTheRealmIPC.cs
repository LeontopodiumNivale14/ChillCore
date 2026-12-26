using ChillCore.Reflection;
using Dalamud.Plugin.Ipc.Exceptions;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

using MeshStatus = (uint TerritoryId, bool GroundReady, bool FlightReady, bool JumpsReady, bool IsBuilding, float Progress);
using Address = (int Id, string Name, uint TerritoryId, System.Numerics.Vector3 Position, int? Ward);
using MovementPolicy = (bool UseMount, bool UseMountRoulette, uint MountId, bool UseFlight, bool UseSprint, uint MinMountDistance, uint MinRunDistance);
using Mender = (uint BaseId, string Name, uint TerritoryId, System.Numerics.Vector3 Position);
using PartialPathResult = (bool ReachedDestination, uint TerritoryId, System.Numerics.Vector3 Position);

namespace ChillCore.IPC.Plugins;

/// <summary>
/// Travel settings for just the one trip. Anything you leave null is up to MappingTheRealm <br></br>
/// Dalamud copies this over by the property names, so DON'T rename any of these (they have to match theirs)
/// </summary>
public sealed record MovementOptions
{
    public string? Profile { get; init; }
    public bool? PreferCheapest { get; init; }
    public bool? PreferFastest { get; init; }
    public int? MinimumPaidTravelSavingsSeconds { get; init; }
    public bool? UseMount { get; init; }
    public bool? UseMountRoulette { get; init; }
    public uint? MountId { get; init; }
    public bool? UseFlight { get; init; }
    public bool? UseSprint { get; init; }
    public uint? MinMountDistance { get; init; }
    public uint? MinRunDistance { get; init; }
    public bool? UseAetherytes { get; init; }
    public bool? UseAethernet { get; init; }
    public bool? UseWarps { get; init; }
    public bool? UseChocoboPorter { get; init; }
    public bool? UseConnectionCheck { get; init; }
    public int? MinimumGilReserve { get; init; }
    public uint[]? ExcludedAetheryteIds { get; init; }
}

/// <summary>Gets you places. Used to be vnavmesh doing this, but this one handles the teleports/aethernet/zone borders too</summary>
public sealed class MappingTheRealmIPC
{
    public const string Name = "MappingTheRealm";
    public bool Installed => DalamudReflector.HasPlugin(Name);

    public MappingTheRealmIPC() => IceIPC.Init(this, Name);

    // No SafeWrapper here on purpose. It'd give you back a null Task when a call fails, and then you'd never see the actual error...

    // Status
    [IceIPC] public readonly Func<int> ApiVersion = null!;
    [IceIPC] public readonly Func<bool> IsReady = null!;
    [IceIPC] public readonly Func<bool> IsPathing = null!;
    [IceIPC] public readonly Func<bool> IsPathingForCaller = null!;
    [IceIPC] public readonly Func<bool> IsMoving = null!;
    [IceIPC] public readonly Func<bool> IsPathfinding = null!;
    [IceIPC] public readonly Func<MeshStatus> GetMeshStatus = null!;
    [IceIPC] public readonly Func<string> GetNavigationStatus = null!;
    [IceIPC] public readonly Func<bool> CanFly = null!;

    // Lookups
    [IceIPC] public readonly Func<Vector3, bool?> IsLandable = null!;
    [IceIPC] public readonly Func<Vector3?> GetMapFlagPosition = null!;
    [IceIPC] public readonly Func<Address[]> GetAddresses = null!;
    [IceIPC] public readonly Func<uint, uint[]> GetFishingWaterBodies = null!;

    // These all go through the methods further down, that way you get cancelling, the version check, and the default values
#pragma warning disable CS0649 // IceIPC fills these in
    [IceIPC("GetMovementPolicy")] private readonly Func<MovementPolicy> MovementPolicyIpc = null!;
    [IceIPC("GetProfiles")] private readonly Func<string[]> ProfilesIpc = null!;
    [IceIPC("GetNearestPointOnMesh")] private readonly Func<Vector3, float, float, Vector3?> NearestPointOnMeshIpc = null!;
    [IceIPC("GetFloor")] private readonly Func<Vector3, bool, float, Vector3?> FloorIpc = null!;
    [IceIPC("Stop")] private readonly Action StopIpc = null!;

    [IceIPC] private readonly Func<Vector3, Vector3, bool, CancellationToken, Task<Vector3[]>> CalculatePath = null!;
    [IceIPC] private readonly Func<Vector3, Vector3, bool, CancellationToken, Task<float?>> GetPathDistance = null!;
    [IceIPC] private readonly Func<Vector3, bool, Task> MoveTo = null!;
    [IceIPC] private readonly Func<Vector3[], bool, Task> MoveAlongPath = null!;

    [IceIPC] private readonly Func<uint, MovementOptions?, Task> PathToTerritory = null!;
    [IceIPC] private readonly Func<uint, Vector3, MovementOptions?, Task> PathTo = null!;
    [IceIPC] private readonly Func<uint, Vector3, MovementOptions?, Task<PartialPathResult>> PathToAllowPartial = null!;
    [IceIPC] private readonly Func<uint, Vector3, float, bool, MovementOptions?, Task> PathToArea = null!;
    [IceIPC] private readonly Func<Task> PathToMapFlag = null!;
    [IceIPC] private readonly Func<uint, Task> VisitWorld = null!;
    [IceIPC] private readonly Func<uint, Vector3, CancellationToken, MovementOptions?, Task<bool>> CanReach = null!;
    [IceIPC] private readonly Func<(uint TerritoryId, Vector3 Position)[], CancellationToken, Task<int>> FindClosestDestination = null!;
    [IceIPC] private readonly Func<uint, Vector3, CancellationToken, Task<string>> SimulateRoute = null!;

    [IceIPC] private readonly Func<uint, Vector3, uint, float, MovementOptions?, Task> PathToInteractable = null!;
    [IceIPC] private readonly Func<uint, uint, float, MovementOptions?, Task> PathToInteractableById = null!;
    [IceIPC] private readonly Func<uint, Vector3, uint[], MovementOptions?, Task> PathToAnyInteractable = null!;
    [IceIPC] private readonly Func<uint[], MovementOptions?, Task> PathToNearestInteractable = null!;
    [IceIPC] private readonly Func<uint, MovementOptions?, Task> PathToEnpc = null!;
    [IceIPC] private readonly Func<uint[], MovementOptions?, Task> PathToNearestEnpc = null!;
    [IceIPC] private readonly Func<uint[], MovementOptions?, Task> PathToNearestEobj = null!;
    [IceIPC] private readonly Func<CancellationToken, Task<Mender[]>> GetMenders = null!;
    [IceIPC] private readonly Func<MovementOptions?, Task> PathToNearestMender = null!;

    [IceIPC] private readonly Func<int, Task> PathToAddress = null!;
    [IceIPC] private readonly Func<uint, Vector3, int, MovementOptions?, Task> PathToHousing = null!;
    [IceIPC] private readonly Func<uint, int, int, MovementOptions?, Task> PathToHousingPlot = null!;
    [IceIPC] private readonly Func<uint, Vector3, uint, int, MovementOptions?, Task> PathToHousingInteractable = null!;

    [IceIPC] private readonly Func<Task<int>> BuildFishingSpots = null!;
    [IceIPC] private readonly Func<uint, uint, Task> TravelToFishingWaterBody = null!;

    [IceIPC] private readonly Func<uint, Task<Dictionary<uint, string>>> GetLandmarks = null!;
    [IceIPC] private readonly Func<uint, uint, Task<(Vector3 Center, Vector3 Size, float Yaw, bool Cylinder)[]>> GetLandmarkAreas = null!;
    [IceIPC] private readonly Func<uint, Vector3, Task<uint[]>> LandmarksAt = null!;
    [IceIPC] private readonly Func<uint, uint, Task> TravelToLandmark = null!;
    [IceIPC] private readonly Func<uint, Task<byte[]>> GetUndiscoveredRegions = null!;
    [IceIPC] private readonly Func<uint, byte, Task> ExploreRegion = null!;

    [IceIPC] private readonly Func<uint, Vector2[], float, byte, float, Task<string>> AddAvoidanceArea = null!;
    [IceIPC] private readonly Func<string, Task<bool>> RemoveAvoidanceArea = null!;
#pragma warning restore CS0649

    /// <summary>True if it's loaded AND actually answering us. Check this one before you go calling stuff</summary>
    public bool IsAvailable
    {
        get
        {
            try { return ApiVersion() >= 1; }
            catch (IpcNotReadyError) { return false; }
        }
    }

    public MovementPolicy GetMovementPolicy()
    {
        RequireVersion();
        return MovementPolicyIpc();
    }

    public string[] GetProfiles()
    {
        RequireVersion();
        return ProfilesIpc();
    }

    // Mesh stuff
    public Vector3? GetNearestPointOnMesh(Vector3 point, float horizontalRange = 5, float verticalRange = 5) =>
        NearestPointOnMeshIpc(point, horizontalRange, verticalRange);

    public Vector3? GetFloor(Vector3 point, bool allowUnreachable = false, float radius = 5) =>
        FloorIpc(point, allowUnreachable, radius);

    public Task<Vector3[]> CalculatePathAsync(Vector3 from, Vector3 to, bool fly, CancellationToken token = default) =>
        CalculatePath(from, to, fly, token);

    public Task<float?> GetPathDistanceAsync(Vector3 from, Vector3 to, bool fly, CancellationToken token = default) =>
        GetPathDistance(from, to, fly, token);

    // Moving around in the zone you're already in
    public Task MoveToAsync(Vector3 point, bool fly, CancellationToken token = default) =>
        RunRouteAsync(() => MoveTo(point, fly), token);

    public Task MoveAlongPathAsync(Vector3[] points, bool fly, CancellationToken token = default) =>
        RunRouteAsync(() => MoveAlongPath(points, fly), token);

    // Going anywhere, other zones too
    public Task PathToTerritoryAsync(uint territory, CancellationToken token, MovementOptions? movementOptions = null) =>
        RunRouteAsync(() => PathToTerritory(territory, movementOptions), token);

    public Task PathToAsync(uint territory, Vector3 position, CancellationToken token, MovementOptions? movementOptions = null) =>
        RunRouteAsync(() => PathTo(territory, position, movementOptions), token);

    public async Task<PartialPathResult> PathToAllowPartialAsync(uint territory, Vector3 position, CancellationToken token, MovementOptions? movementOptions = null)
    {
        token.ThrowIfCancellationRequested();
        RequireVersion();
        var route = PathToAllowPartial(territory, position, movementOptions);
        var wait = route.WaitAsync(token);
        using var cancellation = token.Register(Stop);
        return await wait;
    }

    public Task PathToAreaAsync(uint territory, Vector3 center, float radius, bool includeHeight, CancellationToken token, MovementOptions? movementOptions = null) =>
        RunRouteAsync(() => PathToArea(territory, center, radius, includeHeight, movementOptions), token);

    public Task PathToMapFlagAsync(CancellationToken token = default) =>
        RunRouteAsync(() => PathToMapFlag(), token);

    public Task VisitWorldAsync(uint worldId, CancellationToken token) =>
        RunRouteAsync(() => VisitWorld(worldId), token);

    public Task<bool> CanReachAsync(uint territory, Vector3 position, CancellationToken token, MovementOptions? movementOptions = null)
    {
        token.ThrowIfCancellationRequested();
        RequireVersion();
        return CanReach(territory, position, token, movementOptions).WaitAsync(token);
    }

    public Task<int> FindClosestDestinationAsync((uint TerritoryId, Vector3 Position)[] destinations, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        RequireVersion();
        return FindClosestDestination(destinations, token).WaitAsync(token);
    }

    public Task<string> SimulateRouteAsync(uint territory, Vector3 point, CancellationToken token = default)
    {
        RequireVersion();
        return SimulateRoute(territory, point, token);
    }

    // Going to npcs / objects
    public Task PathToInteractableAsync(uint territory, Vector3 position, uint baseId, CancellationToken token, float range = 0, MovementOptions? movementOptions = null) =>
        RunRouteAsync(() => PathToInteractable(territory, position, baseId, range, movementOptions), token);

    public Task PathToInteractableAsync(uint territory, uint baseId, CancellationToken token, float range = 0, MovementOptions? movementOptions = null) =>
        RunRouteAsync(() => PathToInteractableById(territory, baseId, range, movementOptions), token);

    public Task PathToAnyInteractableAsync(uint territory, Vector3 position, uint[] baseIds, CancellationToken token, MovementOptions? movementOptions = null) =>
        RunRouteAsync(() => PathToAnyInteractable(territory, position, baseIds, movementOptions), token);

    public Task PathToNearestInteractableAsync(uint[] ids, CancellationToken token = default, MovementOptions? options = null) =>
        RunRouteAsync(() => PathToNearestInteractable(ids, options), token);

    public Task PathToEnpcAsync(uint enpcId, CancellationToken token, MovementOptions? movementOptions = null) =>
        RunRouteAsync(() => PathToEnpc(enpcId, movementOptions), token);

    public Task PathToNearestEnpcAsync(uint[] ids, CancellationToken token = default, MovementOptions? options = null) =>
        RunRouteAsync(() => PathToNearestEnpc(ids, options), token);

    public Task PathToNearestEobjAsync(uint[] eobjIds, CancellationToken token, MovementOptions? movementOptions = null) =>
        RunRouteAsync(() => PathToNearestEobj(eobjIds, movementOptions), token);

    public Task<Mender[]> GetMendersAsync(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        RequireVersion();
        return GetMenders(token).WaitAsync(token);
    }

    public Task PathToNearestMenderAsync(CancellationToken token, MovementOptions? movementOptions = null) =>
        RunRouteAsync(() => PathToNearestMender(movementOptions), token);

    // Housing / saved addresses
    public Task PathToAddressAsync(int id, CancellationToken token = default) =>
        RunRouteAsync(() => PathToAddress(id), token);

    public Task PathToHousingAsync(uint territory, Vector3 position, int ward, CancellationToken token, MovementOptions? movementOptions = null) =>
        RunRouteAsync(() => PathToHousing(territory, position, ward, movementOptions), token);

    public Task PathToHousingPlotAsync(uint territory, int ward, int plot, CancellationToken token, MovementOptions? movementOptions = null) =>
        RunRouteAsync(() => PathToHousingPlot(territory, ward, plot, movementOptions), token);

    public Task PathToHousingInteractableAsync(uint territory, Vector3 position, uint baseId, int ward, CancellationToken token, MovementOptions? movementOptions = null) =>
        RunRouteAsync(() => PathToHousingInteractable(territory, position, baseId, ward, movementOptions), token);

    // Fishing
    public Task<int> BuildFishingSpotsAsync() => BuildFishingSpots();

    public Task TravelToFishingWaterBodyAsync(uint territory, uint waterBody, CancellationToken token = default) =>
        RunRouteAsync(() => TravelToFishingWaterBody(territory, waterBody), token);

    // Landmarks / map exploration
    public Task<Dictionary<uint, string>> GetLandmarksAsync(uint territory)
    {
        RequireVersion();
        return GetLandmarks(territory);
    }

    public Task<(Vector3 Center, Vector3 Size, float Yaw, bool Cylinder)[]> GetLandmarkAreasAsync(uint territory, uint place)
    {
        RequireVersion();
        return GetLandmarkAreas(territory, place);
    }

    public Task<uint[]> LandmarksAtAsync(uint territory, Vector3 point)
    {
        RequireVersion();
        return LandmarksAt(territory, point);
    }

    public Task TravelToLandmarkAsync(uint territory, uint place, CancellationToken token = default) =>
        RunRouteAsync(() => TravelToLandmark(territory, place), token);

    public Task<byte[]> GetUndiscoveredRegionsAsync(uint territoryId, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        RequireVersion();
        return GetUndiscoveredRegions(territoryId).WaitAsync(token);
    }

    public Task ExploreRegionAsync(uint territoryId, byte region, CancellationToken token) =>
        RunRouteAsync(() => ExploreRegion(territoryId, region), token);

    // Avoidance areas
    public Task<string> AddAvoidanceAreaAsync(uint territory, Vector2[] points, float radius, byte modes = 3, float penalty = 0)
    {
        RequireVersion();
        return AddAvoidanceArea(territory, points, radius, modes, penalty);
    }

    public Task<bool> RemoveAvoidanceAreaAsync(string id)
    {
        RequireVersion();
        return RemoveAvoidanceArea(id);
    }

    public void Stop()
    {
        try { StopIpc(); }
        catch (IpcNotReadyError) { }
    }

    // Finishes once the route does. Cancelling the token stops your character too
    private async Task RunRouteAsync(Func<Task> start, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        RequireVersion();
        var wait = start().WaitAsync(token);
        // This NEEDS to be after WaitAsync. Other way around, cancelling ends the await first and Stop never gets to run...
        using var cancellation = token.Register(Stop);
        await wait;
    }

    private void RequireVersion()
    {
        if (ApiVersion() < 1)
            throw new InvalidOperationException("This call requires MappingTheRealm IPC version 1 or later.");
    }
}
