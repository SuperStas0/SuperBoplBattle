using BoplFixedMath;
using HarmonyLib;

namespace SuperBoplBattle;

[HarmonyPatch(typeof(AbilitySpawner), nameof(AbilitySpawner.UpdateSim))]
public static class NaturalSpawns {
    private static readonly AccessTools.FieldRef<AbilitySpawner, Fix> delay = AccessTools.FieldRefAccess<AbilitySpawner, Fix>("SpawnDelay");
    private static readonly AccessTools.FieldRef<AbilitySpawner, int> limit = AccessTools.FieldRefAccess<AbilitySpawner, int>("MaxSpawns");
    private static readonly AccessTools.FieldRef<AbilitySpawner, int> spawns = AccessTools.FieldRefAccess<AbilitySpawner, int>("spawns");

    [HarmonyPrefix]
    private static bool prefix(AbilitySpawner __instance) {
        if (!Round.modded) return true;
        var amount = Round.spawnAmount;
        if (amount <= 0 || spawns(__instance) >= amount) return false;
        delay(__instance) = (Fix)(long)Round.spawnInterval;
        limit(__instance) = amount;
        return true;
    }
}
