using HarmonyLib;
using System;
using System.Reflection;
using Vintagestory.API.Common.Entities;

namespace BunnyPet;

[HarmonyPatch]
public static class BlockBunnyGrowthPatch
{
    private static MethodBase TargetMethod()
    {
        var growType = AccessTools.TypeByName(
            "Vintagestory.GameContent.EntityBehaviorGrow"
        );

        if (growType == null)
        {
            throw new InvalidOperationException(
                "Could not find Vintagestory.GameContent.EntityBehaviorGrow."
            );
        }

        return AccessTools.Method(
            growType,
            "BecomeAdult",
            new[] { typeof(Entity), typeof(bool) }
        ) ?? throw new InvalidOperationException(
            "Could not find EntityBehaviorGrow.BecomeAdult(Entity, bool)."
        );
    }

    [HarmonyPrefix]
    private static bool Prefix(Entity ___entity)
    {
        if (!BunnyPetModSystem.Config.BlockGrowth)
        {
            return true;
        }

        return !BunnyPetModSystem.IsBabyBunny(___entity);
    }
}
