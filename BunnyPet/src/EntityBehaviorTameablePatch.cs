using HarmonyLib;
using PetAI;
using System;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;

namespace BunnyPet;

[HarmonyPatch(typeof(EntityBehaviorTameable), nameof(EntityBehaviorTameable.Initialize))]
public static class EntityBehaviorTameableGrowthPatch
{
    public static readonly string[] StopGrowthPlants =
    [
        "game:flower-westerngorse-free"
    ];

    public static readonly string[] AllowGrowthPlants =
    [
        "game:flower-horsetail-free"
    ];

    [HarmonyPostfix]
    private static void Postfix(Entity ___entity)
    {
        BunnyGrowthState.EnsureInitialized(___entity);
    }
}

[HarmonyPatch(typeof(EntityBehaviorTameable), nameof(EntityBehaviorTameable.OnInteract))]
public static class EntityBehaviorTameableGrowthInteractionPatch
{
    [HarmonyPrefix]
    private static bool Prefix(
        Entity ___entity,
        EntityAgent byEntity,
        ItemSlot itemslot,
        EnumInteractMode mode,
        ref EnumHandling handled)
    {
        if (mode != EnumInteractMode.Interact
            || !BunnyPetModSystem.IsBabyBunny(___entity)
            || byEntity is not EntityPlayer player
            || itemslot?.Itemstack?.Collectible?.Code == null)
        {
            return true;
        }

        var tameable = ___entity.GetBehavior<EntityBehaviorTameable>();
        if (tameable == null
            || string.IsNullOrEmpty(tameable.OwnerId)
            || tameable.OwnerId != player.PlayerUID)
        {
            return true;
        }

        var plantCode = itemslot.Itemstack.Collectible.Code;
        if (!plantCode.Domain.Equals("game", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var plantCodeString = $"{plantCode.Domain}:{plantCode.Path}";
        bool? growthAllowed = null;
        if (Array.IndexOf(EntityBehaviorTameableGrowthPatch.StopGrowthPlants, plantCodeString) >= 0)
        {
            growthAllowed = false;
        }
        else if (Array.IndexOf(EntityBehaviorTameableGrowthPatch.AllowGrowthPlants, plantCodeString) >= 0)
        {
            growthAllowed = true;
        }

        if (growthAllowed == null)
        {
            return true;
        }

        BunnyGrowthState.SetAllowed(___entity, growthAllowed.Value);
        itemslot.TakeOut(1);
        itemslot.MarkDirty();
        handled = EnumHandling.PreventDefault;
        return false;
    }
}
