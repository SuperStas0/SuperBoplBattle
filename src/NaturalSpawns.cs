using BoplFixedMath;
using HarmonyLib;

namespace SuperBoplBattle;

[HarmonyPatch(typeof(AbilitySpawner), nameof(AbilitySpawner.UpdateSim))]
public static class NaturalSpawns {
    [HarmonyPrefix]
    private static bool prefix() {
        return !Round.modded || Features.naturalSpawns.Value;
    }
}
