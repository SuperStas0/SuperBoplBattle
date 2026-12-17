using System.Collections.Generic;
using BoplFixedMath;
using HarmonyLib;

namespace SuperBoplBattle;

public static class RockCancel {
    private static readonly AccessTools.FieldRef<BounceBall, Fix> elapsed = AccessTools.FieldRefAccess<BounceBall, Fix>("timeSinceActivation");
    private static readonly AccessTools.FieldRef<BounceBall, bool> exiting = AccessTools.FieldRefAccess<BounceBall, bool>("IsExiting");
    private static readonly AccessTools.FieldRef<BounceBall, Fix> exitElapsed = AccessTools.FieldRefAccess<BounceBall, Fix>("timeSinceExitStarted");
    private static readonly HashSet<BounceBall> roped = new HashSet<BounceBall>();
    private static readonly HashSet<BounceBall> cancelled = new HashSet<BounceBall>();
    private static readonly Fix speedup = (Fix)2L;

    private static bool enabled {
        get { return Round.modded && AbilitySettings.rockCancel.Value; }
    }

    [HarmonyPatch(typeof(BounceBall), nameof(BounceBall.UpdateSim))]
    public static class RopeCheck {
        [HarmonyPrefix]
        private static void prefix(BounceBall __instance) {
            if (enabled && __instance.ropeBody != null && __instance.ropeBody.enabled) roped.Add(__instance);
        }
    }

    [HarmonyPatch(typeof(BounceBall), nameof(BounceBall.LateUpdateSim))]
    public static class JumpCheck {
        [HarmonyPrefix]
        private static void prefix(BounceBall __instance, Player ___player, Fix SimDeltaTime) {
            var wasRoped = roped.Remove(__instance);
            if (___player == null) return;
            if (exiting(__instance)) {
                if (cancelled.Contains(__instance)) exitElapsed(__instance) += (speedup - Fix.One) * GameTime.FixedDeltaTime(___player.Id, SimDeltaTime);
                return;
            }
            if (!enabled || wasRoped || !___player.jumpButton_PressedThisFrame()) return;
            elapsed(__instance) = __instance.maxDuration + Fix.One;
            cancelled.Add(__instance);
        }
    }

    [HarmonyPatch(typeof(BounceBall), nameof(BounceBall.OnEnterAbility))]
    public static class Reset {
        [HarmonyPrefix]
        private static void prefix(BounceBall __instance) {
            cancelled.Remove(__instance);
        }
    }
}
