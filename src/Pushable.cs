using System.Collections.Generic;
using System.Runtime.CompilerServices;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;

namespace SuperBoplBattle;

public static class Pushable {
    private class Target {
        public FixTransform transform;
        public BlackHole hole;
        public IPhysicsCollider collider;
    }

    private static readonly List<MonoBehaviour> tracked = new List<MonoBehaviour>();
    private static readonly ConditionalWeakTable<Shockwave, List<Target>> pushed = new ConditionalWeakTable<Shockwave, List<Target>>();

    public static void track(MonoBehaviour item) {
        tracked.Add(item);
    }

    private static string nameOf(MonoBehaviour item) {
        if (item is BlackHole) return "Black hole";
        if (item is TeleportIndicator) return "Teleport";
        return "Revival";
    }

    public static void collect(Shockwave wave, Vec2 center, Fix reach) {
        pushed.Remove(wave);
        if (!Round.local) return;
        tracked.RemoveAll(item => item == null);
        var list = new List<Target>();
        foreach (var item in tracked) {
            if (!item.isActiveAndEnabled || !AbilitySettings.pushable(nameOf(item))) continue;
            var transform = item.GetComponent<FixTransform>();
            if (transform == null || transform.IsDestroyed) continue;
            var circle = item.GetComponent<DPhysicsCircle>();
            var limit = reach + (circle != null ? circle.radius : Fix.Zero);
            if (Vec2.SqrMagnitude(transform.position - center) > limit * limit) continue;
            var target = new Target();
            target.transform = transform;
            target.hole = item as BlackHole;
            target.collider = circle;
            if (target.hole == null && target.collider == null) continue;
            list.Add(target);
        }
        if (list.Count > 0) pushed.Add(wave, list);
    }

    public static void push(Shockwave wave, Vec2 center, Fix strength, Fix scale, Fix curve) {
        List<Target> list;
        if (!pushed.TryGetValue(wave, out list)) return;
        foreach (var target in list) {
            if (target.transform == null || target.transform.IsDestroyed) continue;
            var position = target.transform.position;
            var offset = position - center;
            var force = strength / Fix.Max(Vec2.SqrMagnitude(offset) / (Fix)10L, (Fix)1.5) * scale;
            var vector = Vec2.NormalizedSafe(offset) * force * curve;
            if (target.hole != null) target.hole.AddForce(vector);
            else target.collider.AddForceAtPosition(vector, position, ForceMode2D.Impulse);
        }
    }
}

[HarmonyPatch(typeof(BlackHole), "Awake")]
public static class PushableHole {
    [HarmonyPostfix]
    private static void postfix(BlackHole __instance) {
        Pushable.track(__instance);
    }
}

[HarmonyPatch(typeof(TeleportIndicator), "Awake")]
public static class PushableTeleport {
    [HarmonyPostfix]
    private static void postfix(TeleportIndicator __instance) {
        Pushable.track(__instance);
    }
}

[HarmonyPatch(typeof(RevivePositionIndicator), "Awake")]
public static class PushableRevival {
    [HarmonyPostfix]
    private static void postfix(RevivePositionIndicator __instance) {
        Pushable.track(__instance);
    }
}

[HarmonyPatch(typeof(Shockwave), "ActivateShockWave")]
public static class PushableWave {
    [HarmonyPrefix]
    private static void prefix(Shockwave __instance, FixTransform ___fixTrans, Fix ___radius, Fix ___scale) {
        Pushable.collect(__instance, ___fixTrans.position, ___radius * ___scale);
    }
}

[HarmonyPatch(typeof(Shockwave), "UpdateHitObjects")]
public static class PushableForce {
    [HarmonyPrefix]
    private static void prefix(AnimationCurveFixed ___forceCurve01, Fix ___timeAlive, out Fix __state) {
        __state = ___forceCurve01.Evaluate(___timeAlive);
    }

    [HarmonyPostfix]
    private static void postfix(Shockwave __instance, FixTransform ___fixTrans, AnimationCurveFixed ___forceCurve01, Fix ___timeAlive, Fix ___defaultForce, Fix ___scale, Fix __state) {
        if (___timeAlive > Tools.Duration(___forceCurve01)) return;
        Pushable.push(__instance, ___fixTrans.position, ___defaultForce, ___scale, __state);
    }
}
