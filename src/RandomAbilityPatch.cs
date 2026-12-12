using System;
using HarmonyLib;
using UnityEngine;

namespace SuperBoplBattle;

[HarmonyPatch(typeof(RandomAbility), nameof(RandomAbility.GetRandomAbilityPrefab), new Type[] { typeof(NamedSpriteList), typeof(NamedSpriteList) })]
public static class RandomAbilityPatch {
    [HarmonyPrefix]
    private static bool prefix(ref NamedSprite __result, NamedSpriteList abilityIcons, NamedSpriteList abilityIcons_demo) {
        if (!Round.modded) return true;
        __result = OffensiveStart.next(abilityIcons, abilityIcons_demo) ?? AbilityRoll.pick(abilityIcons, abilityIcons_demo, null);
        return false;
    }
}

[HarmonyPatch(typeof(RandomAbility), nameof(RandomAbility.GetRandomAbilityPrefab), new Type[] { typeof(NamedSpriteList), typeof(NamedSpriteList), typeof(Sprite) })]
public static class RandomAbilityBubblePatch {
    [HarmonyPrefix]
    private static bool prefix(ref NamedSprite __result, NamedSpriteList abilityIcons, NamedSpriteList abilityIcons_demo, Sprite notAllowedSprite) {
        if (!Round.modded) return true;
        __result = AbilityRoll.pick(abilityIcons, abilityIcons_demo, notAllowedSprite);
        return false;
    }
}
