using System.Collections.Generic;
using HarmonyLib;

namespace SuperBoplBattle;

[HarmonyPatch(typeof(CharacterSelectBox), nameof(CharacterSelectBox.OnEnterSelect))]
public static class JoinRandomizer {
    [HarmonyPrefix]
    private static void prefix(CharacterSelectBox __instance, out bool __state) {
        __state = __instance.menuState == CharSelectMenu.join;
    }

    [HarmonyPostfix]
    private static void postfix(CharacterSelectBox __instance, bool __state) {
        if (!__state) return;
        var slots = new List<SelectAbility>();
        for (var i = 2; i <= 4; i++) {
            var slot = __instance.selectables[i] as SelectAbility;
            if (slot != null && !slot.Skip) slots.Add(slot);
        }
        if (slots.Count == 0) return;
        var index = slots[0].abilityIcons.sprites.FindIndex(sprite => sprite.associatedGameObject != null && sprite.associatedGameObject.GetComponent<RandomAbility>() != null);
        if (index < 0) return;
        foreach (var slot in slots) {
            slot.Select(index);
        }
        __instance.UpdatePlayerInit();
    }
}
