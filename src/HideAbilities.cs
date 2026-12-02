using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace SuperBoplBattle;

public static class HideAbilities {
    public class Owner {
        public SlimeController slime;
    }

    public static readonly ConditionalWeakTable<AbilityReadyIndicator, Owner> owners = new ConditionalWeakTable<AbilityReadyIndicator, Owner>();
    public static Sprite question;

    public static SlimeController slimeOf(AbilityReadyIndicator indicator) {
        Owner owner;
        if (!owners.TryGetValue(indicator, out owner)) {
            var follow = indicator.GetComponent<FollowTransform>();
            if (follow == null || follow.Leader == null) return null;
            owner = new Owner();
            owner.slime = follow.Leader.GetComponent<SlimeController>();
            owners.Add(indicator, owner);
        }
        return owner.slime;
    }

    public static void findQuestion(SlimeController slime) {
        if (question != null) return;
        var index = JoinRandomizer.indexIn(slime.abilityIcons);
        if (index >= 0) question = slime.abilityIcons.sprites[index].sprite;
    }
}

[HarmonyPatch(typeof(AbilityReadyIndicator), nameof(AbilityReadyIndicator.Update))]
public static class HideAbilitiesUpdate {
    [HarmonyPostfix]
    private static void postfix(AbilityReadyIndicator __instance) {
        var renderer = __instance.GetSpriteRen();
        if (renderer == null) return;
        var question = HideAbilities.question;
        if (!Round.anyHidden && (question == null || renderer.sprite != question)) return;
        var slime = HideAbilities.slimeOf(__instance);
        if (slime == null || slime.AbilityReadyIndicators == null) return;
        HideAbilities.findQuestion(slime);
        question = HideAbilities.question;
        if (question == null) return;
        var slot = Array.IndexOf(slime.AbilityReadyIndicators, __instance);
        if (slot < 0) return;
        if (Round.isHidden(slot)) {
            if (renderer.sprite != question) __instance.SetSprite(question, false);
        }
        else if (renderer.sprite == question) __instance.SetSprite(__instance.GetPrimarySprite(), false);
    }
}

[HarmonyPatch(typeof(AbilityReadyIndicator), nameof(AbilityReadyIndicator.OverrideSprite))]
public static class HideAbilitiesOverride {
    [HarmonyPrefix]
    private static void prefix(AbilityReadyIndicator __instance) {
        var question = HideAbilities.question;
        var renderer = __instance.GetSpriteRen();
        if (question != null && renderer != null && renderer.sprite == question) __instance.SetSprite(__instance.GetPrimarySprite(), false);
    }
}
