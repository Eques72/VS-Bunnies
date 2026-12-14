using HarmonyLib;
using PetAI;
using System.Collections.Generic;
using System.Reflection.Emit;

namespace BunnyPet;

/// <summary>
/// An attempt at workaround for Null except 
/// </summary>
[HarmonyPatch(typeof(EntityBehaviorGrowBecomeAdultPatch), nameof(EntityBehaviorGrowBecomeAdultPatch.Postfix))]
public static class PetAIGrowthPostfixNullGuardPatch
{
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var continueLabel = new Label();
        var guardedInstructions = new List<CodeInstruction>
        {
            new(OpCodes.Ldarg_1),
            new(OpCodes.Brtrue, continueLabel),
            new(OpCodes.Ret),
            new CodeInstruction(OpCodes.Nop) { labels = [continueLabel] }
        };

        guardedInstructions.AddRange(instructions);
        return guardedInstructions;
    }
}
