using System.Collections.Generic;
using System.Reflection.Emit;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;

namespace SuperBoplBattle;

[HarmonyPatch(typeof(SlimeController))]
public static class SlotInputPatch {
    [HarmonyTranspiler]
    [HarmonyPatch("OldUpdate")]
    private static IEnumerable<CodeInstruction> update(IEnumerable<CodeInstruction> instructions) {
        var target = typeof(Player).GetMethod(nameof(Player.AbilityButtonIsDown));
        var replacement = typeof(AbilitySlots).GetMethod(nameof(AbilitySlots.buttonDown));
        var codes = new List<CodeInstruction>();
        var replaced = 0;
        foreach (var code in instructions) {
            if (!code.Calls(target)) {
                codes.Add(code);
                continue;
            }
            var load = new CodeInstruction(OpCodes.Ldarg_0);
            load.labels.AddRange(code.labels);
            codes.Add(load);
            codes.Add(new CodeInstruction(OpCodes.Call, replacement));
            replaced++;
        }
        if (replaced == 0) throw new System.InvalidOperationException("SlimeController.OldUpdate: ability button calls not found");
        return codes;
    }

    [HarmonyTranspiler]
    [HarmonyPatch("EnterAbility")]
    private static IEnumerable<CodeInstruction> enter(IEnumerable<CodeInstruction> instructions) {
        var field = typeof(PlayerInfo).GetField(nameof(PlayerInfo.AbilityButtonUsedIndex012));
        var replacement = typeof(AbilitySlots).GetMethod(nameof(AbilitySlots.usedButton));
        var codes = new List<CodeInstruction>(instructions);
        for (var i = 1; i < codes.Count; i++) {
            if (!codes[i].StoresField(field) || !codes[i - 1].IsLdarg(1)) continue;
            var load = new CodeInstruction(OpCodes.Ldarg_0);
            load.labels.AddRange(codes[i - 1].labels);
            codes[i - 1] = load;
            codes.Insert(i, new CodeInstruction(OpCodes.Ldarg_1));
            codes.Insert(i + 1, new CodeInstruction(OpCodes.Call, replacement));
            return codes;
        }
        throw new System.InvalidOperationException("SlimeController.EnterAbility: button index store not found");
    }
}

[HarmonyPatch(typeof(SlimeController), nameof(SlimeController.AddAdditionalAbility))]
public static class PickupSlotPatch {
    [HarmonyPrefix]
    private static bool prefix(SlimeController __instance, AbilityMonoBehaviour ability, Sprite indicatorSprite, GameObject abilityPrefab) {
        if (!Round.modded) return true;
        var count = __instance.abilities == null ? 0 : __instance.abilities.Count;
        var limit = AbilitySlots.cap(__instance);
        if (count >= 3 && limit >= 3) return true;
        if (count == 0) {
            create(__instance, indicatorSprite, abilityPrefab);
            return false;
        }
        replace(__instance, Mathf.Min(count, limit) - 1, ability, indicatorSprite, abilityPrefab);
        return false;
    }

    private static Fix[] timers(SlimeController slime) {
        return Traverse.Create(slime).Field<Fix[]>("abilityCooldownTimers").Value;
    }

    private static void replace(SlimeController slime, int index, AbilityMonoBehaviour ability, Sprite sprite, GameObject prefab) {
        slime.abilities[index] = ability;
        if (!slime.isAbilitylessClone) {
            var current = PlayerHandler.Get().GetPlayer(slime.playerNumber).CurrentAbilities;
            if (current != null && index < current.Count) current[index] = prefab;
        }
        slime.AbilityReadyIndicators[index].SetSprite(sprite);
        slime.AbilityReadyIndicators[index].ResetAnimation();
        timers(slime)[index] = (Fix)100000L;
        AudioManager.Get().Play("abilityPickup");
    }

    private static void create(SlimeController slime, Sprite sprite, GameObject prefab) {
        var instance = FixTransform.InstantiateFixed(prefab, Vec2.zero);
        instance.SetActive(false);
        slime.abilities = new List<AbilityMonoBehaviour> { instance.GetComponent<AbilityMonoBehaviour>() };
        var revive = slime.GetPlayerCollision().reviveEffectPrefab;
        var player = PlayerHandler.Get().GetPlayer(slime.playerNumber);
        var indicator = Object.Instantiate(revive.AbilityReadyIndicators[2]).GetComponent<AbilityReadyIndicator>();
        indicator.SetSprite(sprite);
        indicator.Init();
        indicator.SetColor(revive.teamColors.teamColors[player.Team].fill);
        indicator.GetComponent<FollowTransform>().Leader = slime.transform;
        indicator.gameObject.SetActive(true);
        indicator.InstantlySyncTransform();
        timers(slime)[0] = (Fix)100L;
        slime.AbilityReadyIndicators = new AbilityReadyIndicator[] { indicator };
        AudioManager.Get().Play("abilityPickup");
    }
}

[HarmonyPatch(typeof(GameSessionHandler), "SpawnPlayers")]
public static class SpawnPlayersSlotPatch {
    [HarmonyPostfix]
    private static void postfix(SlimeController[] ___slimeControllers) {
        foreach (var slime in ___slimeControllers) {
            AbilitySlots.arrange(slime);
        }
    }
}

[HarmonyPatch(typeof(PlayerCollision), nameof(PlayerCollision.SpawnClone))]
public static class SpawnCloneSlotPatch {
    [HarmonyPostfix]
    private static void postfix(SlimeController __result) {
        AbilitySlots.arrange(__result);
    }
}
