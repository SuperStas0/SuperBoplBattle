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
        var interval = Round.spawnInterval;
        if (amount <= 0 || interval <= 0 || spawns(__instance) >= amount) return false;
        delay(__instance) = (Fix)(long)interval;
        limit(__instance) = amount;
        return true;
    }
}
