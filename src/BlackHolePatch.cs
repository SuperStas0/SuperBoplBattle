using System.Runtime.CompilerServices;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;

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
            if (!Round.modded) return;
            var uses = Round.holeUses;
            if (uses == Round.unlimited) {
                ___ability.isCastable = true;
                return;
            }
            if (uses <= 1) return;
            Casts used;
            if (!casts.TryGetValue(___ability, out used)) {
                used = new Casts();
                casts.Add(___ability, used);
            }
            used.count++;
            if (used.count < uses) ___ability.isCastable = true;
        }
    }

    private static Fix growInverse = Fix.One;
    private static Fix shrinkInverse = Fix.Zero;
    private static bool found;
    private static int attempts;

    private static void look() {
        attempts++;
        foreach (var ray in Resources.FindObjectsOfTypeAll<ShootScaleChange>()) {
            if (ray.ScaleChangerPrefab == null || ray.blackHoleGrowthInverse01 == Fix.Zero) continue;
            if (ray.ScaleChangerPrefab.multiplier > Fix.Zero) {
                growInverse = ray.blackHoleGrowthInverse01;
                found = true;
            }
            else shrinkInverse = ray.blackHoleGrowthInverse01;
        }
        if (found || attempts >= 3) Plugin.log.LogInfo("Black hole ray inverses: grow " + (float)growInverse + ", shrink " + (float)shrinkInverse);
    }

    [HarmonyPatch(typeof(BlackHole), "Awake")]
    public static class Scale {
        [HarmonyPostfix]
        private static void postfix(BlackHole __instance, ref Fix ___mass) {
            if (!Round.modded) return;
            var steps = Round.holeScale;
            if (steps == 0) return;
            if (!found && attempts < 3) look();
            var grow = Fix.One / growInverse + __instance.baseGrowth;
            if (grow <= Fix.Zero) grow = Fix.One + __instance.baseGrowth;
            var shrink = shrinkInverse == Fix.Zero ? grow : Fix.Abs(Fix.One / shrinkInverse + __instance.baseGrowth);
            if (shrink <= Fix.Zero) shrink = grow;
            if (steps > 0) ___mass = __instance.startingMass + grow * (Fix)(long)steps;
            else ___mass = -__instance.startingMass - shrink * (Fix)(long)(-steps - 1);
        }
    }
}
