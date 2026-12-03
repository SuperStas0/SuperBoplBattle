using System;
using BoplFixedMath;
using HarmonyLib;

namespace SuperBoplBattle;

[HarmonyPatch(typeof(PlayerPhysics), nameof(PlayerPhysics.Jump))]
public static class JumpHeight {
    [HarmonyPrefix]
    private static void prefix(PlayerPhysics __instance, out Fix __state) {
        __state = __instance.jumpStrength;
        var multiplier = Round.jumpMultiplier;
        if (multiplier != 1.0) __instance.jumpStrength = __state * (Fix)Math.Sqrt(multiplier);
    }

    [HarmonyFinalizer]
    private static void finalizer(PlayerPhysics __instance, Fix __state) {
        __instance.jumpStrength = __state;
    }
}
