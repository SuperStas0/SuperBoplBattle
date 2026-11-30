using HarmonyLib;
using UnityEngine;

namespace SuperBoplBattle;

[HarmonyPatch(typeof(MainMenu), "Start")]
public static class VanillaOptionsPatch {
    [HarmonyPrefix]
    private static void prefix(MainMenu __instance) {
        var items = __instance.ConfiguredMenuItems;
        var index = items.FindIndex(item => {
            var selector = item.GetComponentInChildren<SettingSelector>(true);
            return selector != null && selector.setting != null && selector.setting.IndexOf("abilities", System.StringComparison.OrdinalIgnoreCase) >= 0;
        });
        if (index < 0) return;
        var removed = items[index];
        var previous = removed.GetComponent<RectTransform>().anchoredPosition;
        items.RemoveAt(index);
        for (var i = index; i < items.Count; i++) {
            var rect = items[i].GetComponent<RectTransform>();
            var next = rect.anchoredPosition;
            rect.anchoredPosition = previous;
            previous = next;
        }
        removed.SetActive(false);
    }
}
