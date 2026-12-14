using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;

namespace BunnyPet;

internal static class BunnyGrowthState
{
    internal const string DomesticationStatusAttribute = "domesticationstatus";
    internal const string GrowthAllowedAttribute = "bunnyGrowthAllowed";

    internal static bool IsAllowed(Entity entity)
    {
        EnsureInitialized(entity);

        return entity.WatchedAttributes
            .GetTreeAttribute(DomesticationStatusAttribute)?
            .GetBool(GrowthAllowedAttribute, true) ?? true;
    }

    internal static void SetAllowed(Entity entity, bool allowed)
    {
        if (!BunnyPetModSystem.IsBabyBunny(entity))
        {
            return;
        }

        var status = entity.WatchedAttributes.GetOrAddTreeAttribute(DomesticationStatusAttribute);
        status.SetBool(GrowthAllowedAttribute, allowed);
        entity.WatchedAttributes.MarkPathDirty(DomesticationStatusAttribute);
    }

    internal static void EnsureInitialized(Entity entity)
    {
        if (!BunnyPetModSystem.IsBabyBunny(entity))
        {
            return;
        }

        var status = entity.WatchedAttributes.GetOrAddTreeAttribute(DomesticationStatusAttribute);
        if (status.HasAttribute(GrowthAllowedAttribute))
        {
            return;
        }

        status.SetBool(GrowthAllowedAttribute, true);
        entity.WatchedAttributes.MarkPathDirty(DomesticationStatusAttribute);
    }
}
