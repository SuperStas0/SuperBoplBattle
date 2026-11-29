using System.Collections.Generic;
using HarmonyLib;

namespace RandomizerBoplBattle;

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
        var list = slots[0].abilityIcons;
        var limit = SteamManager.instance.dlc.HasDLC() ? list.sprites.Count : __instance.abilityGrid.abilityIcons_demo.sprites.Count;
        var pool = AbilityRoll.rollable(list, limit, null);
        foreach (var slot in slots) {
            if (pool.Count == 0) pool = AbilityRoll.rollable(list, limit, null);
            var pick = UnityEngine.Random.Range(0, pool.Count);
            slot.Select(pool[pick]);
            pool.RemoveAt(pick);
        }
        __instance.UpdatePlayerInit();
    }
}
