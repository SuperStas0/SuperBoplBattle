using BoplFixedMath;
using HarmonyLib;
using UnityEngine;

namespace SuperBoplBattle;

public static class Projectiles {
    private static bool shot(GameObject item) {
        if (item.GetComponent<Orb>() != null) return false;
        return item.GetComponent<Projectile>() != null || item.GetComponent<Missile>() != null || item.GetComponent<Grenade>() != null;
    }

    public static void apply(MonoBehaviour collider, IPhysicsCollider shape) {
        var scale = Round.projectileScale;
        var speed = Round.projectileSpeed;
        if (scale == 1.0 && speed == 1.0) return;
        var item = collider.gameObject;
        if (!shot(item)) return;
        if (scale != 1.0) shape.Scale = shape.Scale * (Fix)scale;
        if (speed == 1.0) return;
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
