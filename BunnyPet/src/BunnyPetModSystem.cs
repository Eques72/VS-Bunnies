using HarmonyLib;
using System;
using Vintagestory.API.Common;

namespace BunnyPet;

public sealed class BunConfig
{
    public float TemporalProtectionRadius { get; set; } = 6f;
    public float TemporalStabilityLossReductionPercent { get; set; } = 0.5f;
    public bool TemporalProtectionDebug { get; set; } = false;
}

public sealed class BunnyPetModSystem : ModSystem
{
    internal static BunConfig Config { get; private set; } = new();

    private const string HarmonyId = "bunnypet.temporalprotection";
    private Harmony? harmony;

    public override void Start(ICoreAPI api)
    {
        base.Start(api);
        api.RegisterEntityBehaviorClass("pettemporalprotection", typeof(EntityBehaviorPetTemporalProtection));

        try
        {
            Config = api.LoadModConfig<BunConfig>("bunconfig.json") ?? new BunConfig();
            api.Logger.Event("Loaded BunnyPet configuration.");
        }
        catch
        {
            Config = new BunConfig();
            api.Logger.Error("Failed to load BunnyPet configuration. Falling back to defaults.");
        }

        Config.TemporalProtectionRadius = Math.Clamp(Config.TemporalProtectionRadius, 0.5f, 100f);
        Config.TemporalStabilityLossReductionPercent = Math.Clamp(Config.TemporalStabilityLossReductionPercent, 0f, 1f);
        api.StoreModConfig(Config, "bunconfig.json");

        harmony = new Harmony(HarmonyId);
        harmony.PatchAll();
    }

    public override void Dispose()
    {
        harmony?.UnpatchAll(HarmonyId);
        base.Dispose();
    }
}
