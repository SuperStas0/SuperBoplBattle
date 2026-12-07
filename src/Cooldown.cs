using System.Runtime.CompilerServices;
using BoplFixedMath;
using HarmonyLib;

namespace SuperBoplBattle;

public static class Cooldown {
    private class Slot {
        public int index;
    }

    private static readonly ConditionalWeakTable<AbilityMonoBehaviour, Slot> slots = new ConditionalWeakTable<AbilityMonoBehaviour, Slot>();

    public static void track(SlimeController slime) {
        var list = slime.abilities;
        if (list == null) return;
        for (var i = 0; i < list.Count; i++) {
            var ability = list[i];
            if (ability == null) continue;
            Slot slot;
            if (!slots.TryGetValue(ability, out slot)) {
                slot = new Slot();
                slots.Add(ability, slot);
            }
            slot.index = i;
        }
    }

    public static Fix scale(AbilityMonoBehaviour ability, Fix value) {
        if (GameLobby.isOnlineGame || GameLobby.isPlayingAReplay) return value;
        if (value <= Fix.Zero || value >= (Fix)1000L) return value;
        Slot slot;
        var multiplier = Round.cooldownMultiplier(slots.TryGetValue(ability, out slot) ? slot.index : 0);
        var result = value;
        if (multiplier >= 0.0) result = value * (Fix)multiplier;
        else if (Features.cooldownTenths.Value != 10.0) result = value * (Fix)(Features.cooldownTenths.Value / 10.0);
        var own = Round.ownCooldown(ability);
        if (own != 1.0) result = result * (Fix)own;
        if (result == value) return value;
        if (result <= Fix.Zero) return (Fix)0.001;
        return result;
    }
}

[HarmonyPatch(typeof(SlimeController), nameof(SlimeController.UpdateSim))]
public static class CooldownSlotPatch {
    [HarmonyPrefix]
    private static void prefix(SlimeController __instance) {
        Cooldown.track(__instance);
    }
}

[HarmonyPatch(typeof(Ability), nameof(Ability.GetCooldown))]
public static class AbilityCooldownPatch {
    [HarmonyPostfix]
    private static void postfix(Ability __instance, ref Fix __result) {
        __result = Cooldown.scale(__instance, __result);
    }
}

[HarmonyPatch(typeof(InstantAbility), nameof(InstantAbility.GetCooldown))]
public static class InstantCooldownPatch {
    [HarmonyPostfix]
    private static void postfix(InstantAbility __instance, ref Fix __result) {
        __result = Cooldown.scale(__instance, __result);
    }
}
