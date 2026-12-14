using Vintagestory.API.Common.Entities;

namespace BunnyPet;

public sealed class EntityBehaviorPetTemporalProtection : EntityBehavior
{
    public EntityBehaviorPetTemporalProtection(Entity entity) : base(entity)
    {
    }

    public override string PropertyName() => "pettemporalprotection";
}
