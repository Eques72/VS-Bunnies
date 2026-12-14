using HarmonyLib;
using System;
using System.Reflection;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;

namespace BunnyPet;

internal static class BunnyBabyReplacement
{
    private const string NormalPrefix = "bunny-";
    private const string DwarfPrefix = "bunny-dwarf-";
    private const string NameTagTypeName = "Vintagestory.GameContent.EntityBehaviorNameTag";

    private static readonly Type? NameTagType = AccessTools.TypeByName(NameTagTypeName);
    private static readonly MethodInfo? GetBehaviorMethod = FindGetBehaviorMethod();

    internal static string? GetDwarfCode(Entity entity)
    {
        if (!TryGetBabyVariants(entity, out var type, out var gender) || IsDwarf(entity))
        {
            return null;
        }

        return $"{BunnyPetModSystem.BunnyDomain}:{DwarfPrefix}{type}-baby-{gender}";
    }

    internal static string? GetNormalCode(Entity entity)
    {
        if (!TryGetBabyVariants(entity, out var type, out var gender) || !IsDwarf(entity))
        {
            return null;
        }

        return $"{BunnyPetModSystem.BunnyDomain}:{NormalPrefix}{type}-baby-{gender}";
    }

    internal static bool TryReplace(Entity source, string replacementCode)
    {
        Entity? replacement = null;
        var spawned = false;

        try
        {
            var targetProperties = source.World.GetEntityType(new AssetLocation(replacementCode));
            if (targetProperties == null)
            {
                LogFailure(source, $"Entity type '{replacementCode}' was not found.");
                return false;
            }

            replacement = source.World.ClassRegistry.CreateEntity(targetProperties);
            if (replacement == null)
            {
                LogFailure(source, $"Entity type '{replacementCode}' could not be created.");
                return false;
            }

            replacement.Pos.SetFrom(source.Pos);
            TransferState(source, replacement);

            source.World.SpawnEntity(replacement);
            spawned = true;

            // Retry the optional name transfer at that point (might not always work for the first time at TransferState).
            CopyName(source, replacement);

            if (!replacement.Alive
                || replacement.EntityId == 0
                || source.World.GetEntityById(replacement.EntityId) != replacement)
            {
                throw new InvalidOperationException(
                    $"Replacement '{replacementCode}' did not spawn successfully.");
            }

            source.Die(EnumDespawnReason.Expire, null);
            if (source.Alive)
            {
                throw new InvalidOperationException("The original baby bunny could not be despawned.");
            }

            return true;
        }
        catch (Exception exception)
        {
            if (spawned && replacement?.Alive == true)
            {
                replacement.Die(EnumDespawnReason.Expire, null);
            }

            source.World.Logger.Error(
                "[BunnyPet] Failed to replace baby bunny {0} with '{1}'. Original entity was preserved when possible. {2}",
                source.EntityId,
                replacementCode,
                exception);
            return false;
        }
    }

    private static void TransferState(Entity source, Entity replacement)
    {
        // ownership, obedience, domestication progress, breeding settings
        CopyTreeAttribute(source, replacement, "domesticationstatus");

        CopyName(source, replacement);

        replacement.WatchedAttributes.SetInt(
            "textureIndex",
            source.WatchedAttributes.GetInt("textureIndex", 0));
        replacement.WatchedAttributes.SetInt(
            "generation",
            source.WatchedAttributes.GetInt("generation", 0));

        CopyTreeAttribute(source, replacement, "health");
        CopyTreeAttribute(source, replacement, "hunger");
    }

    private static void CopyTreeAttribute(Entity source, Entity replacement, string name)
    {
        var attribute = source.WatchedAttributes.GetAttribute(name);
        if (attribute != null)
        {
            replacement.WatchedAttributes.SetAttribute(name, attribute.Clone());
        }
    }

    private static void CopyName(Entity source, Entity replacement)
    {
        try
        {
            var sourceNameTag = GetNameTag(source);
            var replacementNameTag = GetNameTag(replacement);
            if (sourceNameTag == null || replacementNameTag == null)
            {
                return;
            }

            var displayName = sourceNameTag.GetType().GetProperty("DisplayName")?.GetValue(sourceNameTag) as string;
            var setName = replacementNameTag.GetType().GetMethod(
                "SetName",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null,
                [typeof(string)],
                null);
            setName?.Invoke(replacementNameTag, [displayName]);
        }
        catch
        {
            //TO DO find a safer way to handle name transfer
            //TO DO empty catch case
            if (source != null)
                source.World.Logger.Error(
                "[BunnyPet] Failed to fetch a baby bunny name while transfering data to/from dwarf version."
                );
        }
    }

    private static object? GetNameTag(Entity entity)
    {
        if (NameTagType == null || GetBehaviorMethod == null)
        {
            return null;
        }

        return GetBehaviorMethod.MakeGenericMethod(NameTagType).Invoke(entity, null);
    }

    private static MethodInfo? FindGetBehaviorMethod()
    {
        foreach (var method in typeof(Entity).GetMethods(BindingFlags.Instance | BindingFlags.Public))
        {
            if (method.Name == "GetBehavior"
                && method.IsGenericMethodDefinition
                && method.GetParameters().Length == 0)
            {
                return method;
            }
        }

        return null;
    }

    private static bool TryGetBabyVariants(Entity entity, out string type, out string gender)
    {
        type = string.Empty;
        gender = string.Empty;

        if (!BunnyPetModSystem.IsBabyBunny(entity)
            || !entity.Code.Domain.Equals(BunnyPetModSystem.BunnyDomain, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var parts = entity.Code.Path.Split('-', StringSplitOptions.RemoveEmptyEntries);
        var variantOffset = IsDwarf(entity) ? 2 : 1;
        if (parts.Length != variantOffset + 3
            || !parts[variantOffset + 1].Equals("baby", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        type = parts[variantOffset];
        gender = parts[variantOffset + 2];
        return !string.IsNullOrEmpty(type) && !string.IsNullOrEmpty(gender);
    }

    private static bool IsDwarf(Entity entity)
    {
        return entity.Code.Path.StartsWith(DwarfPrefix, StringComparison.OrdinalIgnoreCase);
    }

    private static void LogFailure(Entity source, string message)
    {
        source.World.Logger.Error(
            "[BunnyPet] Could not replace baby bunny {0}: {1}",
            source.EntityId,
            message);
    }
}
