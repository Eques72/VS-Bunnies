using HarmonyLib;
using PetAI;
using System;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;

namespace BunnyPet;

[HarmonyPatch(typeof(EntityBehaviorTameable), nameof(EntityBehaviorTameable.OnInteract))]
public static class EntityBehaviorTameableGrowthInteractionPatch
{
    public static readonly string[] StopGrowthPlants =
    [
        "game:flower-westerngorse-free"
    ];

    public static readonly string[] AllowGrowthPlants =
    [
        "game:flower-horsetail-free"
    ];

    [HarmonyPrefix]
    private static bool Prefix(
        Entity ___entity,
        EntityAgent byEntity,
        ItemSlot itemslot,
        EnumInteractMode mode,
        ref EnumHandling handled)
    {
        if (___entity.World.Side != EnumAppSide.Server
            || mode != EnumInteractMode.Interact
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
        string? replacementCode = null;
        if (Array.IndexOf(EntityBehaviorTameableGrowthInteractionPatch.StopGrowthPlants, plantCodeString) >= 0)
        {
            replacementCode = BunnyBabyReplacement.GetDwarfCode(___entity);
        }
        else if (Array.IndexOf(EntityBehaviorTameableGrowthInteractionPatch.AllowGrowthPlants, plantCodeString) >= 0)
        {
            replacementCode = BunnyBabyReplacement.GetNormalCode(___entity);
        }

        if (replacementCode == null)
        {
            return true;
        }

        if (BunnyBabyReplacement.TryReplace(___entity, replacementCode))
        {
            itemslot.TakeOut(1);
            itemslot.MarkDirty();
        }

        handled = EnumHandling.PreventDefault;
        return false;
    }
}
