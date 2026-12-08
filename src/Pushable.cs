using System.Collections.Generic;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;

namespace SuperBoplBattle;

public static class Pushable {
    private const double holeWeight = 1.25;
    private const double markerWeight = 0.4;
    private static readonly List<MonoBehaviour> tracked = new List<MonoBehaviour>();

    public static void track(MonoBehaviour item) {
        tracked.Add(item);
    }

    private static string nameOf(MonoBehaviour item) {
        if (item is BlackHole) return "Black hole";
        if (item is TeleportIndicator) return "Teleport";
        return "Revival";
    }

    private static Fix total(AnimationCurveFixed curve, bool everyFrame) {
        var sum = curve.Evaluate(Fix.Zero);
        if (!everyFrame) return sum;
        var step = Updater.standardFixedDeltaTime;
        if (step <= Fix.Zero) return sum;
        var duration = Tools.Duration(curve);
        for (var time = Fix.Zero; time <= duration; time += step) {
            sum += curve.Evaluate(time);
        }
        return sum;
    }

    public static void push(Vec2 center, Fix reach, Fix strength, Fix scale, AnimationCurveFixed curve, bool everyFrame) {
        if (!Round.local) return;
        tracked.RemoveAll(item => item == null);
        Fix? sum = null;
        foreach (var item in tracked) {
            if (!item.isActiveAndEnabled || !AbilitySettings.pushable(nameOf(item))) continue;
            var transform = item.GetComponent<FixTransform>();
            if (transform == null || transform.IsDestroyed) continue;
            var circle = item.GetComponent<DPhysicsCircle>();
            var hole = item as BlackHole;
            if (hole == null && circle == null) continue;
            var limit = reach + (circle != null ? circle.radius : Fix.Zero);
            var position = transform.position;
            var offset = position - center;
            if (Vec2.SqrMagnitude(offset) > limit * limit) continue;
            if (!sum.HasValue) sum = total(curve, everyFrame);
            var force = strength / Fix.Max(Vec2.SqrMagnitude(offset) / (Fix)10L, (Fix)1.5) * scale * sum.Value * (Fix)(hole != null ? holeWeight : markerWeight);
            var vector = Vec2.NormalizedSafe(offset) * force;
            if (hole != null) hole.AddForce(vector);
            else circle.AddForceAtPosition(vector, position, ForceMode2D.Impulse);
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
    private static void prefix(FixTransform ___fixTrans, Fix ___radius, Fix ___scale, Fix ___defaultForce, AnimationCurveFixed ___forceCurve01, bool ___CallEveryFrame) {
        Pushable.push(___fixTrans.position, ___radius * ___scale, ___defaultForce, ___scale, ___forceCurve01, ___CallEveryFrame);
    }
}
