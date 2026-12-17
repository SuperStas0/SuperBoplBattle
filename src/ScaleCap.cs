using System.Collections.Generic;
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
    private static readonly Dictionary<int, Fix> lows = new Dictionary<int, Fix>();
    private static readonly Dictionary<AnimationCurveFixed, Fix> curves = new Dictionary<AnimationCurveFixed, Fix>();
    private static bool relative;
    private static Fix objectUnit;
    private static int inheriting;

    public static bool active {
        get { return Round.modded && Features.bypassScaleCap.Value; }
    }

    public static Fix linear(Fix scale) {
        return linear(scale, threshold, PlayerScale.shrinkSize(threshold));
    }

    public static Fix actual(Fix value) {
        return Fix.Max(actual(value, threshold, PlayerScale.shrinkSize(threshold)), smallest);
    }

    private static Fix linear(Fix scale, Fix low, Fix unit) {
        if (scale >= low) return scale;
        return low + unit * Fix.Ln(scale / low) / ln2;
    }

    private static Fix actual(Fix value, Fix low, Fix unit) {
        if (value >= low) return value;
        return low * Fix.Pow(two, (value - low) / unit);
    }

    private static Fix curveSum(AnimationCurveFixed curve) {
        Fix total;
        if (curves.TryGetValue(curve, out total)) return total;
        total = Fix.Zero;
        var duration = Tools.Duration(curve);
        var step = Updater.standardFixedDeltaTime;
        if (step > Fix.Zero) {
            for (var time = Fix.Zero; time <= duration; time += step) {
                total += curve.Evaluate(time);
            }
        }
        curves[curve] = total;
        return total;
    }

    private static void bound(Component item, ref Fix value, Fix current, ref Fix min, ref Fix max) {
        if (!active) return;
        var id = item.GetInstanceID();
        Fix low;
        if (!lows.TryGetValue(id, out low)) low = min;
        if (objectUnit > Fix.Zero && low > Fix.Zero && current > Fix.Zero && (current < low || value < low)) value = Fix.Max(actual(linear(current, low, objectUnit) + value - current, low, objectUnit), narrowest);
        if (value >= min && value <= max) return;
        if (objectUnit <= Fix.Zero && inheriting <= 0 && item.GetComponentInParent<SlimeController>(true) == null && item.GetComponentInParent<Ability>(true) == null) return;
        if (!lows.ContainsKey(id)) lows[id] = min;
        min = narrowest;
        max = widest;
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
        private static void prefix(ScaleChanger __instance) {
            relative = true;
            objectUnit = Fix.Zero;
            if (!active || __instance.player != null || __instance.spell != null || __instance.victim == null || __instance.victim.IsDestroyed || __instance.scaleAnimation == null) return;
            if (__instance.victim.GetPhysicsParent().fixTrans == null) return;
            var mass = __instance.victim.GetBody().inverseMass;
            var big = mass > Fix.Zero && mass * __instance.victim.Scale > __instance.inverseMassBeforeConsideredBig;
            objectUnit = Fix.Abs(curveSum(__instance.scaleAnimation) * (big ? __instance.smallNonPlayersMultiplier : __instance.multiplier));
        }

        [HarmonyFinalizer]
        private static void finalizer() {
            relative = false;
            objectUnit = Fix.Zero;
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

    [HarmonyPatch]
    public static class Inherit {
        private static IEnumerable<System.Reflection.MethodBase> TargetMethods() {
            yield return AccessTools.Method(typeof(Mine), nameof(Mine.Detonate));
            yield return AccessTools.Method(typeof(GrenadeExplode), nameof(GrenadeExplode.Detonate));
            yield return AccessTools.Method(typeof(FlammableSmoke), nameof(FlammableSmoke.UpdateSim));
            yield return AccessTools.Method(typeof(Missile), nameof(Missile.OnCollide));
            yield return AccessTools.Method(typeof(SmokeGrenadeExplode2), nameof(SmokeGrenadeExplode2.Detonate), new[] { typeof(Vec2), typeof(bool) });
            yield return AccessTools.Method(typeof(ThrowItem2), "SpawnGrenade");
            yield return AccessTools.Method(typeof(ThrowItem), "Fire");
            yield return AccessTools.Method(typeof(BowTransform), "Shoot");
            yield return AccessTools.Method(typeof(UseOrb), "SpawnOrb");
            yield return AccessTools.Method(typeof(SparkShot), "Fire");
            yield return AccessTools.Method(typeof(MachoThrow2), "SpawnBoulder");
            yield return AccessTools.Method(typeof(ShootDuplicator), "duplicateBoplBody");
            yield return AccessTools.Method(typeof(QuickSpell), "Cast");
            yield return AccessTools.Method(typeof(SpikeAttack), nameof(SpikeAttack.Initialize));
        }

        [HarmonyPrefix]
        private static void prefix() {
            inheriting++;
        }

        [HarmonyFinalizer]
        private static void finalizer() {
            inheriting--;
        }
    }

    private static void widen(Component item, ref Fix min, ref Fix max) {
        if (!active || item == null) return;
        var id = item.GetInstanceID();
        if (!lows.ContainsKey(id)) lows[id] = min;
        min = narrowest;
        max = widest;
    }

    [HarmonyPatch(typeof(RocketEngine), nameof(RocketEngine.RocketEngineInit))]
    public static class RocketWiden {
        [HarmonyPrefix]
        private static void prefix(RocketEngine __instance) {
            var hitbox = __instance.GetComponent<DPhysicsBox>();
            if (hitbox != null) widen(hitbox, ref hitbox.MinScale, ref hitbox.MaxScale);
        }
    }

    [HarmonyPatch(typeof(SimpleSparkNode), nameof(SimpleSparkNode.Initialize))]
    public static class SparkNodeWiden {
        [HarmonyPrefix]
        private static void prefix(DPhysicsCircle ___hitbox) {
            if (___hitbox != null) widen(___hitbox, ref ___hitbox.MinScale, ref ___hitbox.MaxScale);
        }
    }

    [HarmonyPatch(typeof(DPhysicsCircle), nameof(DPhysicsCircle.Scale), MethodType.Setter)]
    public static class CircleSetter {
        [HarmonyPrefix]
        private static void prefix(DPhysicsCircle __instance, ref Fix value) {
            bound(__instance, ref value, __instance.Scale, ref __instance.MinScale, ref __instance.MaxScale);
        }
    }

    [HarmonyPatch(typeof(DPhysicsBox), nameof(DPhysicsBox.Scale), MethodType.Setter)]
    public static class BoxSetter {
        [HarmonyPrefix]
        private static void prefix(DPhysicsBox __instance, ref Fix value) {
            bound(__instance, ref value, __instance.Scale, ref __instance.MinScale, ref __instance.MaxScale);
        }
    }

    [HarmonyPatch(typeof(DPhysicsRoundedRect), nameof(DPhysicsRoundedRect.Scale), MethodType.Setter)]
    public static class RoundedRectSetter {
        [HarmonyPrefix]
        private static void prefix(DPhysicsRoundedRect __instance, ref Fix value) {
            bound(__instance, ref value, __instance.Scale, ref __instance.MinScale, ref __instance.MaxScale);
        }
    }
}
