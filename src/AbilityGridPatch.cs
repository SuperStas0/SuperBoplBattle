using System.Collections.Generic;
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
        var border = Traverse.Create(__instance).Field<Image>("borderRenderer").Value;
        var lockIcon = Traverse.Create(__instance).Field<Image>("lockRenderer").Value;
        var images = new List<Image>();
        foreach (var image in __instance.GetComponentsInChildren<Image>(true)) {
            if (image != border && image != lockIcon) images.Add(image);
        }
        handler.tintImages = images.ToArray();
        handler.tintDefaults = images.ConvertAll(image => image.color).ToArray();
    }
}

[HarmonyPatch(typeof(AbilityGrid), "Update")]
public static class AbilityGridUpdatePatch {
    [HarmonyPostfix]
    private static void postfix(AbilityGrid __instance, AbilityGridEntry[] ___grid) {
        var border = __instance.borderImage.color;
        for (var i = 1; i < ___grid.Length; i++) {
            var banned = BannedAbilities.contains(__instance.abilityIcons.sprites[i + 1].name);
            ___grid[i].SetColor(banned ? Color.red : border);
            ___grid[i].GetComponent<ClickHandler>().setTinted(banned);
        }
    }
}
