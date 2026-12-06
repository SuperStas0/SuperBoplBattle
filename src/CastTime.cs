using System;
using System.Runtime.CompilerServices;
using BoplFixedMath;
using HarmonyLib;

namespace SuperBoplBattle;

[HarmonyPatch(typeof(SpriteAnimator), "loopedAnimation")]
public static class CastAnimation {
    private class State {
        public bool owned;
        public double carry;
    }

    private static readonly ConditionalWeakTable<SpriteAnimator, State> states = new ConditionalWeakTable<SpriteAnimator, State>();
    private static readonly Action<SpriteAnimator> step = (Action<SpriteAnimator>)Delegate.CreateDelegate(typeof(Action<SpriteAnimator>), AccessTools.Method(typeof(SpriteAnimator), "loopedAnimation"));
    private static bool stepping;
    private const double fastest = 0.02;

    [HarmonyPrefix]
    private static bool prefix(SpriteAnimator __instance) {
        var multiplier = Round.castMultiplier;
        if (multiplier == 1.0 || stepping) return true;
        State state;
        if (!states.TryGetValue(__instance, out state)) {
            state = new State();
            state.owned = __instance.GetComponent<AbilityMonoBehaviour>() != null;
            states.Add(__instance, state);
        }
        if (!state.owned) return true;
        state.carry += 1.0 / System.Math.Max(multiplier, fastest);
        var count = (int)state.carry;
        state.carry -= count;
        if (count == 0) return false;
        stepping = true;
        try {
            for (var i = 1; i < count; i++) {
                step(__instance);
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
        var multiplier = Round.castMultiplier;
        ___castTime = multiplier == 1.0 ? original.value : original.value * (Fix)multiplier;
        if (___castTime <= Fix.Zero) ___castTime = (Fix)0.001;
    }
}
