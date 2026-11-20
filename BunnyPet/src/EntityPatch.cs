using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;

namespace BunnyPet;

[HarmonyPatch(typeof(Entity), nameof(Entity.ReceiveDamage))]
public static class BunnyImmortalityPatch
{
    [HarmonyPrefix]
    private static void Prefix(Entity __instance, DamageSource damageSource, ref float damage)
    {
        if (__instance.World.Side != EnumAppSide.Server
            || !BunnyPetModSystem.Config.IsImmortal
            || !BunnyPetModSystem.IsBunny(__instance)
            || !BunnyPetModSystem.HasOwner(__instance))
        {
            return;
        }

        damage = 0;
        damageSource.CauseEntity = null;
        damageSource.SourceEntity = null;
    }
}
