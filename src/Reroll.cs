using System.Collections.Generic;
using System.Runtime.CompilerServices;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;

namespace SuperBoplBattle;

public static class Reroll {
    private class Used {
        public int index = -1;
    }

    private class Uses {
        public int count;
    }

    private class Waiting {
        public SlimeController slime;
        public AbilityMonoBehaviour ability;
        public HookshotInstant hook;
    }

    private const int sparkUses = 2;

    private static readonly ConditionalWeakTable<SlimeController, Used> slots = new ConditionalWeakTable<SlimeController, Used>();
    private static readonly ConditionalWeakTable<AbilityMonoBehaviour, Uses> uses = new ConditionalWeakTable<AbilityMonoBehaviour, Uses>();
    private static readonly List<Waiting> waiting = new List<Waiting>();
    private static readonly AccessTools.FieldRef<HookshotInstant, bool> cooldownSet = AccessTools.FieldRefAccess<HookshotInstant, bool>("hasHadCooldownSet");
    private static readonly Fix invisibleCooldown = (Fix)10000L;

    public static void clear() {
        waiting.Clear();
    }

    public static void wait(SlimeController slime, int index, AbilityMonoBehaviour ability, Fix[] timers) {
        var instant = ability as InstantAbility;
        if (instant == null || (!instant.isHookshot && !instant.isInvisibilty)) return;
        HookshotInstant hook = null;
        if (instant.isHookshot) {
            hook = ability.GetComponent<HookshotInstant>();
            if (hook == null) return;
            if (cooldownSet(hook)) {
                replace(slime, index, timers);
                return;
            }
        }
        foreach (var item in waiting) {
            if (item.ability == ability) return;
        }
        var entry = new Waiting();
        entry.slime = slime;
        entry.ability = ability;
        entry.hook = hook;
        waiting.Add(entry);
    }

    public static void finish(SlimeController slime, Fix[] timers) {
        if (waiting.Count == 0) return;
        for (var i = waiting.Count - 1; i >= 0; i--) {
            var item = waiting[i];
            if (item.slime != slime) continue;
            if (item.ability == null || item.ability.IsDestroyed) {
                waiting.RemoveAt(i);
                continue;
            }
            var done = item.hook != null ? cooldownSet(item.hook) : item.ability.GetCooldown() != invisibleCooldown;
            if (!done) continue;
            waiting.RemoveAt(i);
            var index = slime.abilities == null ? -1 : slime.abilities.IndexOf(item.ability);
            if (index >= 0 && Round.rerollActive) replace(slime, index, timers);
        }
    }

    public static void remember(SlimeController slime, int index) {
        slots.GetOrCreateValue(slime).index = index;
    }

    public static int recall(SlimeController slime) {
        Used used;
        return slots.TryGetValue(slime, out used) ? used.index : -1;
    }

    public static bool ready(AbilityMonoBehaviour ability) {
        if (ability == null || ability.IsDestroyed) return false;
        var instant = ability as InstantAbility;
        if (instant != null) {
            if (instant.isHookshot || instant.isInvisibilty || instant.ignoreNextCooldown) return false;
        }
        else if (ability.GetComponent<PlaceSparkNode>() != null) {
            var counter = uses.GetOrCreateValue(ability);
            counter.count++;
            if (counter.count < sparkUses) return false;
        }
        return true;
    }

    private static Sprite spriteOf(NamedSpriteList list, AbilityMonoBehaviour ability) {
        var name = ability.gameObject.name;
        if (name.EndsWith("(Clone)")) name = name.Substring(0, name.Length - 7);
        foreach (var entry in list.sprites) {
            if (entry.associatedGameObject != null && entry.associatedGameObject.name == name) return entry.sprite;
        }
        return null;
    }

    public static void replace(SlimeController slime, int index, Fix[] timers) {
        if (index < 0 || slime.abilities == null || index >= slime.abilities.Count || index >= timers.Length) return;
        var current = slime.abilities[index];
        if (current == null || SteamManager.instance == null) return;
        var list = SteamManager.instance.abilityIcons;
        var excluded = spriteOf(list, current);
        var picked = Mirror.active ? Mirror.pick(slime.playerNumber, index, list, excluded) : AbilityRoll.pick(list, list, excluded);
        if (picked.associatedGameObject == null) return;
        var item = FixTransform.InstantiateFixed(picked.associatedGameObject, Vec2.zero);
        var ability = item.GetComponent<AbilityMonoBehaviour>();
        if (ability == null) {
            Object.Destroy(item);
            return;
        }
        item.SetActive(false);
        slime.abilities[index] = ability;
        var player = PlayerHandler.Get().GetPlayer(slime.playerNumber);
        if (player != null && player.CurrentAbilities != null && index < player.CurrentAbilities.Count) player.CurrentAbilities[index] = item;
        if (slime.AbilityReadyIndicators != null && index < slime.AbilityReadyIndicators.Length && slime.AbilityReadyIndicators[index] != null) {
            slime.AbilityReadyIndicators[index].SetSprite(picked.sprite);
            slime.AbilityReadyIndicators[index].ResetAnimation();
        }
        timers[index] = Fix.Zero;
        Cooldown.track(slime);
    }
}

[HarmonyPatch(typeof(SlimeController), "EnterAbility", new System.Type[] { typeof(int), typeof(bool) })]
public static class RerollEnterPatch {
    [HarmonyPrefix]
    private static void prefix(SlimeController __instance, int abilityIndex) {
        Reroll.remember(__instance, abilityIndex);
    }

    [HarmonyPostfix]
    private static void postfix(SlimeController __instance, int abilityIndex, Fix[] ___abilityCooldownTimers) {
        if (!Round.rerollActive) return;
        var list = __instance.abilities;
        if (list == null || abilityIndex >= list.Count) return;
        var ability = list[abilityIndex];
        if (ability == null || !ability.IsInstant()) return;
        if (Reroll.ready(ability)) Reroll.replace(__instance, abilityIndex, ___abilityCooldownTimers);
        else Reroll.wait(__instance, abilityIndex, ability, ___abilityCooldownTimers);
    }
}

[HarmonyPatch(typeof(SlimeController), nameof(SlimeController.UpdateSim))]
public static class RerollWaitPatch {
    [HarmonyPostfix]
    private static void postfix(SlimeController __instance, Fix[] ___abilityCooldownTimers) {
        Reroll.finish(__instance, ___abilityCooldownTimers);
    }
}

[HarmonyPatch(typeof(GameSessionHandler), "SpawnPlayers")]
public static class RerollClearPatch {
    [HarmonyPrefix]
    private static void prefix() {
        Reroll.clear();
    }
}

[HarmonyPatch(typeof(SlimeController), "onExitAbility")]
public static class RerollExitPatch {
    [HarmonyPostfix]
    private static void postfix(SlimeController __instance, AbilityExitInfo exitInfo, Fix[] ___abilityCooldownTimers) {
        if (!Round.rerollActive || exitInfo.isDead) return;
        var index = Reroll.recall(__instance);
        var list = __instance.abilities;
        if (list == null || index < 0 || index >= list.Count) return;
        var ability = list[index];
        if (ability == null || ability.IsInstant() || !Reroll.ready(ability)) return;
        Reroll.replace(__instance, index, ___abilityCooldownTimers);
    }
}
