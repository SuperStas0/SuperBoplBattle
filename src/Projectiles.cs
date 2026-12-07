using System.Runtime.CompilerServices;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;

namespace SuperBoplBattle;

public static class Projectiles {
    public static bool launching;
    public static bool duplicating;

    private class Ratio {
        public Fix value;
    }

    private class Mark {
    }

    private static readonly ConditionalWeakTable<GameObject, Ratio> ratios = new ConditionalWeakTable<GameObject, Ratio>();
    private static readonly ConditionalWeakTable<GameObject, Mark> copies = new ConditionalWeakTable<GameObject, Mark>();

    private static bool shot(GameObject item) {
        if (item.GetComponent<Orb>() != null) return false;
        return item.GetComponent<Projectile>() != null || item.GetComponent<Missile>() != null || item.GetComponent<Grenade>() != null || item.GetComponent<Mine>() != null;
    }

    public static void markCopy(GameObject item) {
        if (item == null) return;
        copies.Remove(item);
        copies.Add(item, new Mark());
    }

    private static bool isCopy(GameObject item) {
        if (duplicating) return true;
        Mark mark;
        if (copies.TryGetValue(item, out mark)) return true;
        var root = item.transform.root.gameObject;
        return root != item && copies.TryGetValue(root, out mark);
    }

    public static Fix launchFactor(GameObject item) {
        var factor = (Fix)Round.projectileSpeed;
        Ratio ratio;
        if (ratios.TryGetValue(item, out ratio)) factor = factor * ratio.value;
        return factor;
    }

    public static void apply(MonoBehaviour collider, IPhysicsCollider shape) {
        var scale = Round.projectileScale;
        var speed = Round.projectileSpeed;
        if (scale == 1.0 && speed == 1.0) return;
        var item = collider.gameObject;
        if (!shot(item)) return;
        if (isCopy(item)) return;
        if (scale != 1.0) {
            var before = shape.Scale;
            shape.Scale = before * (Fix)scale;
            if (before != Fix.Zero && item.GetComponent<Grenade>() != null) {
                var ratio = new Ratio();
                ratio.value = shape.Scale / before;
                ratios.Remove(item);
                ratios.Add(item, ratio);
            }
        }
        if (speed == 1.0) return;
        var missile = item.GetComponent<Missile>();
        if (missile != null) {
            missile.minimumForwardsSpeed = missile.minimumForwardsSpeed * (Fix)speed;
            missile.accel = missile.accel * (Fix)speed;
            missile.instabilityAccel = missile.instabilityAccel * (Fix)speed;
        }
        var body = item.GetComponent<BoplBody>();
        if (body != null) body.StartVelocity = body.StartVelocity * (Fix)speed;
    }
}

[HarmonyPatch(typeof(DPhysicsCircle), "Initialize")]
public static class CircleProjectilePatch {
    [HarmonyPrefix]
    private static void prefix(DPhysicsCircle __instance) {
        Projectiles.apply(__instance, __instance);
    }
}

[HarmonyPatch(typeof(DPhysicsBox), "Initialize")]
public static class BoxProjectilePatch {
    [HarmonyPrefix]
    private static void prefix(DPhysicsBox __instance) {
        Projectiles.apply(__instance, __instance);
    }
}

[HarmonyPatch(typeof(DPhysicsRoundedRect), "Initialize")]
public static class RectProjectilePatch {
    [HarmonyPrefix]
    private static void prefix(DPhysicsRoundedRect __instance) {
        Projectiles.apply(__instance, __instance);
    }
}

[HarmonyPatch(typeof(ShootDuplicator), "DuplicateObject")]
public static class DuplicatePatch {
    [HarmonyPrefix]
    private static void prefix() {
        Projectiles.duplicating = true;
    }

    [HarmonyPostfix]
    private static void postfix(GameObject __result) {
        Projectiles.markCopy(__result);
    }

    [HarmonyFinalizer]
    private static void finalizer() {
        Projectiles.duplicating = false;
    }
}

[HarmonyPatch(typeof(Fireball), nameof(Fireball.Initialize))]
public static class FireballSpeedPatch {
    [HarmonyPostfix]
    private static void postfix(ref Vec2 ___velocity) {
        var speed = Round.projectileSpeed;
        if (speed != 1.0) ___velocity = ___velocity * (Fix)speed;
    }
}

[HarmonyPatch(typeof(MachoThrow2), "Fire")]
public static class BoulderThrowPatch {
    [HarmonyPrefix]
    private static void prefix(ref Fix ___throwSpeed, ref Fix ___quickThrowStr, ref Fix ___quickThrowChargeScaling, out Fix[] __state) {
        var speed = Round.projectileSpeed;
        if (speed == 1.0) {
            __state = null;
            return;
        }
        __state = new Fix[] { ___throwSpeed, ___quickThrowStr, ___quickThrowChargeScaling };
        ___throwSpeed = ___throwSpeed * (Fix)speed;
        ___quickThrowStr = ___quickThrowStr * (Fix)speed;
        ___quickThrowChargeScaling = ___quickThrowChargeScaling * (Fix)speed;
    }

    [HarmonyFinalizer]
    private static void finalizer(ref Fix ___throwSpeed, ref Fix ___quickThrowStr, ref Fix ___quickThrowChargeScaling, Fix[] __state) {
        if (__state == null) return;
        ___throwSpeed = __state[0];
        ___quickThrowStr = __state[1];
        ___quickThrowChargeScaling = __state[2];
    }
}

[HarmonyPatch(typeof(ThrowItem2), "Fire")]
public static class GrenadeFirePatch {
    [HarmonyPrefix]
    private static void prefix() {
        Projectiles.launching = true;
    }

    [HarmonyFinalizer]
    private static void finalizer() {
        Projectiles.launching = false;
    }
}

[HarmonyPatch(typeof(ThrowItem2), nameof(ThrowItem2.ExitAbility), new System.Type[] { typeof(AbilityExitInfo) })]
public static class GrenadeDropPatch {
    [HarmonyPrefix]
    private static void prefix() {
        Projectiles.launching = true;
    }

    [HarmonyFinalizer]
    private static void finalizer() {
        Projectiles.launching = false;
    }
}

[HarmonyPatch(typeof(BoplBody), nameof(BoplBody.AddForce))]
public static class GrenadeForcePatch {
    [HarmonyPrefix]
    private static void prefix(BoplBody __instance, ref Vec2 f, ForceMode2D forceMode) {
        if (!Projectiles.launching || forceMode != ForceMode2D.Impulse) return;
        var item = __instance.gameObject;
        if (item.GetComponent<Grenade>() == null) return;
        var factor = Projectiles.launchFactor(item);
        if (factor == Fix.One) return;
        f = f * factor;
    }
}

[HarmonyPatch(typeof(SparkShot), "Fire")]
public static class RocketSpawnPatch {
    [HarmonyPostfix]
    private static void postfix(PlayerBody ___body, BoplBody ___sparkBody, Player ___player) {
        var scale = Round.projectileScale;
        if (scale <= 1.0 || ___body == null || ___sparkBody == null) return;
        var origin = ___body.position;
        var position = origin + (Fix)scale * (___sparkBody.position - origin);
        ___sparkBody.position = position;
        var hitbox = ___sparkBody.GetComponent<IPhysicsCollider>();
        if (hitbox != null) hitbox.UpdatePhysicsPositions();
        if (___player != null) ___player.CustomAimAbilityPosition = position;
    }
}
