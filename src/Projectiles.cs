using BoplFixedMath;
using HarmonyLib;
using UnityEngine;

namespace SuperBoplBattle;

public static class Projectiles {
    public static bool launching;

    private static bool shot(GameObject item) {
        if (item.GetComponent<Orb>() != null) return false;
        return item.GetComponent<Projectile>() != null || item.GetComponent<Missile>() != null || item.GetComponent<Grenade>() != null || item.GetComponent<Mine>() != null;
    }

    public static void apply(MonoBehaviour collider, IPhysicsCollider shape) {
        var scale = Round.projectileScale;
        var speed = Round.projectileSpeed;
        if (scale == 1.0 && speed == 1.0) return;
        var item = collider.gameObject;
        if (!shot(item)) return;
        if (scale != 1.0) shape.Scale = shape.Scale * (Fix)scale;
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

[HarmonyPatch(typeof(Fireball), nameof(Fireball.Initialize))]
public static class FireballSpeedPatch {
    [HarmonyPostfix]
    private static void postfix(ref Vec2 ___velocity) {
        var speed = Round.projectileSpeed;
        if (speed != 1.0) ___velocity = ___velocity * (Fix)speed;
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
        var speed = Round.projectileSpeed;
        if (speed == 1.0 || __instance.GetComponent<Grenade>() == null) return;
        f = f * (Fix)speed;
    }
}
