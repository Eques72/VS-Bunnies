using HarmonyLib;
using Vintagestory.API.Common.Entities;
using Vintagestory.GameContent;

namespace BunnyPet;

[HarmonyPatch(typeof(EntityBehaviorTemporalStabilityAffected), nameof(EntityBehaviorTemporalStabilityAffected.OnGameTick))]
public static class TemporalStabilityPatch
{
    [HarmonyPrefix]
    public static void Prefix(EntityBehaviorTemporalStabilityAffected __instance, Entity ___entity)
    {
        if (BunnyPetModSystem.Config.TemporalProtection &&
            ___entity.WatchedAttributes.GetBool(TemporalProtectionSystem.ActiveAttribute) &&
            __instance.TempStabChangeVelocity < 0)
        {
            var rawVelocity = __instance.TempStabChangeVelocity;
            __instance.TempStabChangeVelocity *= ___entity.WatchedAttributes.GetDouble(
                TemporalProtectionSystem.MultiplierAttribute,
                1
            );
            TemporalProtectionSystem.LogVelocity(___entity, rawVelocity, __instance.TempStabChangeVelocity);
        }
    }
}
