using PetAI;
using System;
using System.Collections.Generic;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Config;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace BunnyPet;

public sealed class TemporalProtectionSystem : ModSystem
{
    private readonly record struct ProtectionResult(long EntityId, double Distance, bool Changed);

    internal static TemporalProtectionSystem? Instance { get; private set; }
    internal const string ActiveAttribute = "bunnypet:temporalprotectionactive";
    internal const string MultiplierAttribute = "bunnypet:temporalprotectionmultiplier";

    private const int RefreshIntervalMs = 4400;
    private const int OwnerReconcileIntervalMs = 10 * 60 * 1000; //10 min
    private const long DebugLogIntervalMs = 2000;
    private static readonly Dictionary<long, long> lastVelocityLogMs = new();
    private readonly Dictionary<long, long> selectedBunnyByPlayer = new();
    private ICoreServerAPI? api;
    private long refreshListenerId;
    private long reconcileListenerId;
    private readonly HashSet<string> ownerUids = new(StringComparer.Ordinal);

    public override void StartServerSide(ICoreServerAPI api)
    {
        this.api = api;

        if (!BunnyPetModSystem.Config.TemporalProtection)
        {
            ClearRuntimeState();
            return;
        }

        Instance = this;
        RebuildOwnerSet();
        api.Event.PlayerNowPlaying += OnPlayerNowPlaying;
        api.Event.PlayerLeave += OnPlayerLeave;
        refreshListenerId = api.Event.RegisterGameTickListener(RefreshProtection, RefreshIntervalMs);
        reconcileListenerId = api.Event.RegisterGameTickListener(RebuildOwnerSet, OwnerReconcileIntervalMs);
        RegisterCommands(api);
    }

    public override void Dispose()
    {
        ClearRuntimeState();

        if (refreshListenerId != 0)
        {
            api?.Event.UnregisterGameTickListener(refreshListenerId);
        }

        if (reconcileListenerId != 0)
        {
            api?.Event.UnregisterGameTickListener(reconcileListenerId);
        }

        if (api != null)
        {
            api.Event.PlayerNowPlaying -= OnPlayerNowPlaying;
            api.Event.PlayerLeave -= OnPlayerLeave;
        }

        if (ReferenceEquals(Instance, this))
        {
            Instance = null;
        }

        base.Dispose();
    }

    private void ClearRuntimeState()
    {
        if (api != null)
        {
            foreach (var player in api.World.AllOnlinePlayers)
            {
                ClearPlayerState(player);
            }
        }

        ownerUids.Clear();
        selectedBunnyByPlayer.Clear();
        lastVelocityLogMs.Clear();

        if (ReferenceEquals(Instance, this))
        {
            Instance = null;
        }
    }

    private void ClearPlayerState(IPlayer player)
    {
        player.Entity.WatchedAttributes.SetBool(ActiveAttribute, false);
        player.Entity.WatchedAttributes.SetDouble(MultiplierAttribute, 1);
        selectedBunnyByPlayer.Remove(player.Entity.EntityId);
    }

    internal void OnOwnerAssigned(string ownerId)
    {
        if (!string.IsNullOrEmpty(ownerId))
        {
            ownerUids.Add(ownerId);
        }
    }

    private void OnPlayerNowPlaying(IServerPlayer player)
    {
        ClearPlayerState(player);

        if (HasLoadedOwnedBunny(player.PlayerUID))
        {
            ownerUids.Add(player.PlayerUID);
        }
    }

    private void OnPlayerLeave(IServerPlayer player)
    {
        ClearPlayerState(player);
        ownerUids.Remove(player.PlayerUID);
    }

    private void RefreshProtection(float deltaTime)
    {
        if (api == null)
        {
            return;
        }

        foreach (var ownerUid in ownerUids)
        {
            if (api.World.PlayerByUid(ownerUid) is not IServerPlayer player ||
                player.ConnectionState != EnumClientState.Playing ||
                player.Entity == null)
            {
                continue;
            }

            var result = FindClosestOwnedBunny(player);
            var active = result.EntityId != 0; // TO DO double check that
            var multiplier = active ? 1f - BunnyPetModSystem.Config.TemporalStabilityLossReductionPercent : 1f;
            UpdatePlayerState(player.Entity, active, multiplier, result.EntityId);

            if (BunnyPetModSystem.Config.TemporalProtectionDebug && result.Changed)
            {
                api.Logger.Debug(
                    "[BunnyPet] temporal protection {0} player={1} bunny={2} distance={3:0.00} multiplier={4:0.00}",
                    active ? "enabled" : "disabled",
                    player.PlayerUID,
                    result.EntityId,
                    result.Distance,
                    multiplier
                );
            }
        }
    }

    private void RebuildOwnerSet(float _ = 0)
    {
        if (api == null)
        {
            return;
        }

        var ownersWithLoadedBunnies = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entity in ((IServerWorldAccessor)api.World).LoadedEntities.Values)
        {
            if (!entity.Alive || entity.GetBehavior<EntityBehaviorPetTemporalProtection>() == null)
            {
                continue;
            }

            var ownerId = entity.GetBehavior<EntityBehaviorTameable>()?.OwnerId;
            if (!string.IsNullOrEmpty(ownerId))
            {
                ownersWithLoadedBunnies.Add(ownerId);
            }
        }

        var onlineUids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var player in api.World.AllOnlinePlayers)
        {
                onlineUids.Add(player.PlayerUID);
        }

        ownerUids.Clear();
        ownerUids.UnionWith(ownersWithLoadedBunnies);
        ownerUids.IntersectWith(onlineUids);
    }

    private bool HasLoadedOwnedBunny(string ownerId)
    {
        if (api == null)
        {
            return false;
        }

        foreach (var entity in ((IServerWorldAccessor)api.World).LoadedEntities.Values)
        {
            if (entity.Alive &&
                entity.GetBehavior<EntityBehaviorPetTemporalProtection>() != null &&
                entity.GetBehavior<EntityBehaviorTameable>()?.OwnerId == ownerId)
            {
                return true;
            }
        }

        return false;
    }

    private ProtectionResult FindClosestOwnedBunny(IServerPlayer player)
    {
        var radius = BunnyPetModSystem.Config.TemporalProtectionRadius;
        var bestDistanceSq = radius * radius;
        long entityId = 0;

        api!.World.GetEntitiesAround(player.Entity.Pos.XYZ, radius, radius, entity =>
        {
            if (!entity.Alive || entity.GetBehavior<EntityBehaviorPetTemporalProtection>() == null)
            {
                return true;
            }

            var tameable = entity.GetBehavior<EntityBehaviorTameable>();
            if (tameable?.OwnerId != player.PlayerUID)
            {
                return true;
            }

            var distanceSq = player.Entity.Pos.SquareDistanceTo(entity.Pos);
            if (distanceSq <= bestDistanceSq)
            {
                bestDistanceSq = distanceSq;
                entityId = entity.EntityId;
            }

            return true;
        });

        return new ProtectionResult(entityId, Math.Sqrt(bestDistanceSq), HasChanged(player.Entity, entityId));
    }

    private bool HasChanged(EntityPlayer player, long entityId)
    {
        return !selectedBunnyByPlayer.TryGetValue(player.EntityId, out var selectedBunnyId) ||
            selectedBunnyId != entityId;
    }

    private void UpdatePlayerState(EntityPlayer player, bool active, float multiplier, long bunnyId)
    {
        if (player.WatchedAttributes.GetBool(ActiveAttribute) != active)
        {
            player.WatchedAttributes.SetBool(ActiveAttribute, active);
        }

        if (player.WatchedAttributes.GetDouble(MultiplierAttribute, 1) != multiplier)
        {
            player.WatchedAttributes.SetDouble(MultiplierAttribute, multiplier);
        }

        if (!selectedBunnyByPlayer.TryGetValue(player.EntityId, out var selectedBunnyId) || selectedBunnyId != bunnyId)
        {
            selectedBunnyByPlayer[player.EntityId] = bunnyId;
        }
    }

    //Debug
    private void RegisterCommands(ICoreServerAPI api)
    {
        if(!BunnyPetModSystem.Config.TemporalProtectionDebug)
            return;
        api.ChatCommands.Create("bunnypet")
            .WithDescription("BunnyPet debug controls")
            .RequiresPrivilege(Privilege.controlserver)
            .RequiresPlayer()
            .BeginSubCommand("temporal")
                .BeginSubCommand("set50")
                    .WithDescription("Set your temporal stability to 50%")
                    .HandleWith(args => SetStability(args, 0.5))
                .EndSubCommand()
                .BeginSubCommand("set100")
                    .WithDescription("Set your temporal stability to 100%")
                    .HandleWith(args => SetStability(args, 1))
                .EndSubCommand()
                .BeginSubCommand("status")
                    .WithDescription("Show temporal protection state")
                    .HandleWith(GetStatus)
                .EndSubCommand()
            .EndSubCommand();
    }

    private static TextCommandResult SetStability(TextCommandCallingArgs args, double value)
    {
        var player = args.Caller.Player;
        var behavior = player.Entity.GetBehavior<EntityBehaviorTemporalStabilityAffected>();
        if (behavior == null)
        {
            return TextCommandResult.Error("Temporal stability behavior is unavailable.");
        }

        behavior.OwnStability = value;
        return TextCommandResult.Success($"Temporal stability set to {value:P0}.");
    }

    private static TextCommandResult GetStatus(TextCommandCallingArgs args)
    {
        var player = args.Caller.Player;
        var behavior = player.Entity.GetBehavior<EntityBehaviorTemporalStabilityAffected>();
        if (behavior == null)
        {
            return TextCommandResult.Error("Temporal stability behavior is unavailable.");
        }

        var active = player.Entity.WatchedAttributes.GetBool(ActiveAttribute);
        var multiplier = player.Entity.WatchedAttributes.GetDouble(MultiplierAttribute, 1);
        return TextCommandResult.Success(
            $"stability={behavior.OwnStability:P2}, velocity={behavior.TempStabChangeVelocity:F5}, " +
            $"protected={active}, multiplier={multiplier:F2}"
        );
    }

    internal static void LogVelocity(Entity entity, double rawVelocity, double adjustedVelocity)
    {
        if (!BunnyPetModSystem.Config.TemporalProtectionDebug || entity.Api.Side != EnumAppSide.Server)
        {
            return;
        }

        var now = entity.Api.World.ElapsedMilliseconds;
        if (lastVelocityLogMs.TryGetValue(entity.EntityId, out var previous) && now - previous < DebugLogIntervalMs)
        {
            return;
        }

        lastVelocityLogMs[entity.EntityId] = now;
        entity.Api.Logger.Debug(
            "[BunnyPet] temporal protection applied player={0} stability={1:F4} velocity={2:F6}->{3:F6}",
            entity.EntityId,
            entity.WatchedAttributes.GetDouble("temporalStability", 1),
            rawVelocity,
            adjustedVelocity
        );
    }
}
