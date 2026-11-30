using HarmonyLib;

namespace SuperBoplBattle;

[HarmonyPatch(typeof(CharacterSelectBox), "AdaptToNrOfAbilites")]
public static class AbilityAmountPatch {
    [HarmonyPrefix]
    private static void prefix(CharacterSelectBox __instance, out bool[] __state) {
        __state = new bool[3];
        for (var i = 0; i < 3; i++) {
            var slot = __instance.selectables[i + 2] as SelectAbility;
            __state[i] = slot != null && slot.Skip;
        }
    }

    [HarmonyPostfix]
    private static void postfix(CharacterSelectBox __instance, bool[] __state) {
        var added = false;
        for (var i = 0; i < 3; i++) {
            var slot = __instance.selectables[i + 2] as SelectAbility;
            if (slot == null || slot.Skip) continue;
            slot.enabled = true;
            if (!__state[i]) continue;
            var index = JoinRandomizer.randomIndex(slot);
            if (index >= 0) slot.Select(index);
            added = true;
        }
        if (added) __instance.UpdatePlayerInit();
    }
}
