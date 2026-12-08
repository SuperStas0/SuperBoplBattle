using System.Collections.Generic;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;

namespace SuperBoplBattle;

public static class Pushable {
    private const double holeWeight = 1.5;
    private const double markerWeight = 3;
    private const long playerInverseMass = 35;
    private const long holeBoost = 3;
    private static readonly List<MonoBehaviour> tracked = new List<MonoBehaviour>();
    public static bool waving;

    public static void track(MonoBehaviour item) {
        tracked.Add(item);
    }

    private static string nameOf(MonoBehaviour item) {
        if (item is BlackHole) return "Black hole";
        if (item is TeleportIndicator) return "Teleport";
        return "Revival";
    }

    public static void push(Vec2 center, Fix reach, Fix strength, Fix scale, bool everyFrame) {
        if (!Round.modded) return;
        tracked.RemoveAll(item => item == null);
        var power = (everyFrame ? Fix.One : (Fix)7L) * (scale + Fix.One) / (Fix)2L * strength * (Fix)playerInverseMass;
        foreach (var item in tracked) {
            if (!item.isActiveAndEnabled || !AbilitySettings.pushable(nameOf(item))) continue;
            var transform = item.GetComponent<FixTransform>();
            if (transform == null || transform.IsDestroyed) continue;
            var circle = item.GetComponent<DPhysicsCircle>();
            var hole = item as BlackHole;
            if (hole == null && circle == null || hole != null && everyFrame) continue;
            var limit = reach + (circle != null ? circle.radius : Fix.Zero);
            var position = transform.position;
            var offset = position - center;
            if (Vec2.SqrMagnitude(offset) > limit * limit) continue;
            var speed = power / Fix.Max(Vec2.SqrMagnitude(offset) / (Fix)10L, (Fix)3L) / (Fix)(hole != null ? holeWeight : markerWeight);
            var change = Vec2.NormalizedSafe(offset) * speed;
            if (hole != null) {
                var mass = hole.GetMass();
                if (mass != Fix.Zero) hole.AddForce(change * mass);
                continue;
            }
            var inverse = circle.inverseMass;
            if (inverse > Fix.Zero) circle.AddForceAtPosition(change / inverse, position, ForceMode2D.Force);
        }
    }

    public static bool waved(ref Vec2 velocity, Vec2 force) {
        if (!waving || !Round.modded || !AbilitySettings.pushable("Black hole")) return true;
        velocity = velocity + force * (Fix)holeBoost;
        return false;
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
    private static void prefix(FixTransform ___fixTrans, Fix ___radius, Fix ___scale, Fix ___defaultForce, bool ___CallEveryFrame) {
        Pushable.push(___fixTrans.position, ___radius * ___scale, ___defaultForce, ___scale, ___CallEveryFrame);
    }
}

[HarmonyPatch(typeof(Shockwave), "UpdateHitObjects")]
public static class PushableFrame {
    [HarmonyPrefix]
    private static void prefix() {
        Pushable.waving = true;
    }

    [HarmonyFinalizer]
    private static void finalizer() {
        Pushable.waving = false;
    }
}

[HarmonyPatch(typeof(BlackHole), "AddForce")]
public static class PushableHoleForce {
    [HarmonyPrefix]
    private static bool prefix(Vec2 force, ref Vec2 ___velocity) {
        return Pushable.waved(ref ___velocity, force);
    }
}
