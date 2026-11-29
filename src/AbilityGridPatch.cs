using HarmonyLib;
using UnityEngine;

namespace RandomizerBoplBattle;

[HarmonyPatch(typeof(AbilityGridEntry))]
public static class AbilityGridEntryPatch {
    [HarmonyPrefix]
    [HarmonyPatch(nameof(AbilityGridEntry.Click))]
    private static bool clickPrefix(AbilityGridEntry __instance) {
        __instance.Select();
        return false;
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(AbilityGridEntry.Init))]
    private static void initPostfix(AbilityGridEntry __instance, AbilityGrid grid, int index) {
        var handler = __instance.gameObject.AddComponent<ClickHandler>();
        handler.grid = grid;
        handler.index = index;
    }
}

[HarmonyPatch(typeof(AbilityGrid), "Update")]
public static class AbilityGridUpdatePatch {
    [HarmonyPostfix]
    private static void postfix(AbilityGrid __instance, AbilityGridEntry[] ___grid) {
        for (var i = 1; i < ___grid.Length; i++) {
            var banned = BannedAbilities.contains(__instance.abilityIcons.sprites[i + 1].name);
            ___grid[i].SetColor(banned ? Color.red : __instance.borderImage.color);
        }
    }
}
