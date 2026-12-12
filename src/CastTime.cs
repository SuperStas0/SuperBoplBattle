using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using BoplFixedMath;
using HarmonyLib;

namespace SuperBoplBattle;

[HarmonyPatch(typeof(SpriteAnimator), "loopedAnimation")]
public static class CastAnimation {
    private class State {
        public AbilityMonoBehaviour ability;
        public HashSet<SpriteFrame[]> scaled;
        public double carry;
    }

    private static readonly ConditionalWeakTable<SpriteAnimator, State> states = new ConditionalWeakTable<SpriteAnimator, State>();
    private static readonly Action<SpriteAnimator> step = (Action<SpriteAnimator>)Delegate.CreateDelegate(typeof(Action<SpriteAnimator>), AccessTools.Method(typeof(SpriteAnimator), "loopedAnimation"));
    private static bool stepping;
    private const double fastest = 0.02;

    [HarmonyPrefix]
    private static bool prefix(SpriteAnimator __instance) {
        if (stepping) return true;
        State state;
        if (!states.TryGetValue(__instance, out state)) {
            state = new State();
            state.ability = __instance.GetComponent<AbilityMonoBehaviour>();
            state.scaled = new HashSet<SpriteFrame[]>(AbilitySettings.windupOf(__instance.gameObject));
            state.scaled.UnionWith(AbilitySettings.recoveryOf(__instance.gameObject));
            states.Add(__instance, state);
        }
        if (state.ability == null || !state.scaled.Contains(__instance.GetCurrentAnimation())) {
            state.carry = 0.0;
            return true;
        }
        var multiplier = Round.castMultiplier * Round.ownCast(state.ability);
        if (multiplier == 1.0) return true;
        state.carry += 1.0 / System.Math.Max(multiplier, fastest);
        var count = (int)state.carry;
        state.carry -= count;
        if (count == 0) return false;
        stepping = true;
        try {
            for (var i = 1; i < count; i++) {
                step(__instance);
                if (!state.scaled.Contains(__instance.GetCurrentAnimation())) return false;
            }
        }
        finally {
            stepping = false;
        }
        return true;
    }
}

[HarmonyPatch(typeof(CastSpell), nameof(CastSpell.UpdateSim))]
public static class CastCharge {
    private class Original {
        public Fix value;
    }

    private static readonly ConditionalWeakTable<CastSpell, Original> originals = new ConditionalWeakTable<CastSpell, Original>();

    [HarmonyPrefix]
    private static void prefix(CastSpell __instance, ref Fix ___castTime) {
        Original original;
        if (!originals.TryGetValue(__instance, out original)) {
            original = new Original();
            original.value = ___castTime;
            originals.Add(__instance, original);
        }
        var multiplier = Round.castMultiplier * Round.ownCast(__instance.GetComponent<AbilityMonoBehaviour>());
        ___castTime = multiplier == 1.0 ? original.value : original.value * (Fix)multiplier;
        if (___castTime <= Fix.Zero) ___castTime = (Fix)0.001;
    }
}
