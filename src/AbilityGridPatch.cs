using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace SuperBoplBattle;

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
        handler.icon = Traverse.Create(__instance).Field<Image>("iconRenderer").Value;
        handler.iconDefault = handler.icon.color;
    }
}

[HarmonyPatch(typeof(AbilityGrid), "Update")]
public static class AbilityGridUpdatePatch {
    [HarmonyPostfix]
    private static void postfix(AbilityGrid __instance, AbilityGridEntry[] ___grid) {
        var border = __instance.borderImage.color;
        for (var i = 1; i < ___grid.Length; i++) {
            var handler = ___grid[i].GetComponent<ClickHandler>();
            var banned = BannedAbilities.contains(__instance.abilityIcons.sprites[i + 1].name);
            ___grid[i].SetColor(banned ? tinted(border) : border);
            handler.icon.color = banned ? tinted(handler.iconDefault) : handler.iconDefault;
        }
    }

    private static Color tinted(Color color) {
        return new Color(color.r, color.g * 0.35f, color.b * 0.35f, color.a * 0.7f);
    }
}
