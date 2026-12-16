using HarmonyLib;

namespace SuperBoplBattle;

[HarmonyPatch(typeof(PlayerCollision))]
public static class CloneCap {
    private const int vanilla = 16;
    private const int bypassed = 1000000;

    [HarmonyPrefix]
    [HarmonyPatch(nameof(PlayerCollision.SpawnClone))]
    [HarmonyPatch(nameof(PlayerCollision.SpawnAbilityLessClone))]
    private static void prefix() {
        Constants.MaxClones = Round.modded && Features.bypassCloneCap.Value ? bypassed : vanilla;
    }
}
