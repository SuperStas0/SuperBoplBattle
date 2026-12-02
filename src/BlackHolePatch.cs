using System.Runtime.CompilerServices;
using BoplFixedMath;
using HarmonyLib;

namespace SuperBoplBattle;

public static class BlackHoles {
    private class Casts {
        public int count;
    }

    private static readonly ConditionalWeakTable<Ability, Casts> casts = new ConditionalWeakTable<Ability, Casts>();

    [HarmonyPatch(typeof(BlackHoleClap), "FireCommon")]
    public static class Uses {
        [HarmonyPostfix]
        private static void postfix(Ability ___ability) {
            if (!Round.local) return;
            var uses = Round.holeUses;
            if (uses <= 1) return;
            if (uses >= Round.unlimited) {
                ___ability.isCastable = true;
                return;
            }
            Casts used;
            if (!casts.TryGetValue(___ability, out used)) {
                used = new Casts();
                casts.Add(___ability, used);
            }
            used.count++;
            if (used.count < uses) ___ability.isCastable = true;
        }
    }

    [HarmonyPatch(typeof(BlackHole), "Awake")]
    public static class Scale {
        [HarmonyPostfix]
        private static void postfix(BlackHole __instance, ref Fix ___mass) {
            if (!Round.local) return;
            var steps = Round.holeScale;
            if (steps == 0) return;
            var step = Fix.One + __instance.baseGrowth;
            if (steps > 0) ___mass = __instance.startingMass + step * (Fix)(long)steps;
            else ___mass = -__instance.startingMass + step * (Fix)(long)(steps + 1);
        }
    }
}
