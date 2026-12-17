using BoplFixedMath;
using HarmonyLib;
using UnityEngine;

namespace SuperBoplBattle;

public static class ScaleCap {
    private static readonly Fix threshold = (Fix)0.3;
    private static readonly Fix smallest = (Fix)0.01;
    private static readonly Fix two = (Fix)2L;
    private static readonly Fix ln2 = Fix.Ln((Fix)2L);
    private static readonly Fix widest = (Fix)10000L;
    private static readonly Fix narrowest = (Fix)0.001;
    private static bool relative;

    public static bool active {
        get { return Round.modded && Features.bypassScaleCap.Value; }
    }

    public static Fix linear(Fix scale) {
        if (scale >= threshold) return scale;
        return threshold + PlayerScale.shrinkSize(threshold) * Fix.Ln(scale / threshold) / ln2;
    }

    public static Fix actual(Fix value) {
        if (value >= threshold) return value;
        return Fix.Max(threshold * Fix.Pow(two, (value - threshold) / PlayerScale.shrinkSize(threshold)), smallest);
    }

    private static bool widen(Component item, Fix value, Fix low, Fix high) {
        if (!active || (value >= low && value <= high)) return false;
        return item.GetComponentInParent<SlimeController>(true) != null || item.GetComponentInParent<Ability>(true) != null;
    }

    [HarmonyPatch(typeof(Player), nameof(Player.Scale), MethodType.Setter)]
    public static class PlayerSetter {
        [HarmonyPrefix]
        private static bool prefix(ref Fix ___scale, Fix value) {
            if (!active) return true;
            ___scale = relative ? actual(linear(___scale) + value - ___scale) : Fix.Max(value, smallest);
            return false;
        }
    }

    [HarmonyPatch(typeof(ScaleChanger), nameof(ScaleChanger.UpdateSim))]
    public static class RayChange {
        [HarmonyPrefix]
        private static void prefix() {
            relative = true;
        }

        [HarmonyFinalizer]
        private static void finalizer() {
            relative = false;
        }
    }

    [HarmonyPatch(typeof(SlimeController), nameof(SlimeController.UpdateSim))]
    public static class NomChange {
        [HarmonyPrefix]
        private static void prefix() {
            relative = true;
        }

        [HarmonyFinalizer]
        private static void finalizer() {
            relative = false;
        }
    }

    [HarmonyPatch(typeof(DPhysicsCircle), nameof(DPhysicsCircle.Scale), MethodType.Setter)]
    public static class CircleSetter {
        [HarmonyPrefix]
        private static void prefix(DPhysicsCircle __instance, Fix value) {
            if (!widen(__instance, value, __instance.MinScale, __instance.MaxScale)) return;
            __instance.MinScale = narrowest;
            __instance.MaxScale = widest;
        }
    }

    [HarmonyPatch(typeof(DPhysicsBox), nameof(DPhysicsBox.Scale), MethodType.Setter)]
    public static class BoxSetter {
        [HarmonyPrefix]
        private static void prefix(DPhysicsBox __instance, Fix value) {
            if (!widen(__instance, value, __instance.MinScale, __instance.MaxScale)) return;
            __instance.MinScale = narrowest;
            __instance.MaxScale = widest;
        }
    }

    [HarmonyPatch(typeof(DPhysicsRoundedRect), nameof(DPhysicsRoundedRect.Scale), MethodType.Setter)]
    public static class RoundedRectSetter {
        [HarmonyPrefix]
        private static void prefix(DPhysicsRoundedRect __instance, Fix value) {
            if (!widen(__instance, value, __instance.MinScale, __instance.MaxScale)) return;
            __instance.MinScale = narrowest;
            __instance.MaxScale = widest;
        }
    }
}
