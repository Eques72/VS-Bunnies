using HarmonyLib;
using PetAI;
using Vintagestory.API.Common.Entities;

namespace BunnyPet;

[HarmonyPatch(typeof(EntityBehaviorTameable), "set_OwnerId")]
public static class PetOwnerAssignmentPatch
{
    [HarmonyPostfix]
    public static void Postfix(string value, Entity ___entity)
    {
        if (BunnyPetModSystem.Config.TemporalProtection &&
            ___entity.GetBehavior<EntityBehaviorPetTemporalProtection>() != null &&
            TemporalProtectionSystem.Instance is { } system)
        {
            system.OnOwnerAssigned(value);
        }
    }
}
