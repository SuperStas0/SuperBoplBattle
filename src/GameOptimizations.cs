using BoplFixedMath;
using HarmonyLib;

namespace SuperBoplBattle;

public static class GameOptimizations {
    [HarmonyPatch(typeof(DetPhysics), nameof(DetPhysics.SimulateRopes_parallel))]
    public static class SimulateRopes {
        [HarmonyPrefix]
        private static bool prefix(DetPhysics __instance, Fix SimDeltaTime) {
            if (!Features.optimizeGame.Value) return true;
            if (SimDeltaTime == Fix.Zero) SimDeltaTime = GameTime.FixedTimeStep * (Fix)0.1;
            __instance.SimDeltaTimeThisFrame = SimDeltaTime;
            var bodies = __instance.ropes.ropeBodies;
            for (var i = 0; i < bodies.Length; i++) {
                __instance.SimulateRope(bodies[i], null);
            }
            return false;
        }
    }

    [HarmonyPatch(typeof(DetPhysics), nameof(DetPhysics.UpdateRopeMesh_parallell))]
    public static class UpdateRopeMesh {
        private static readonly AccessTools.FieldRef<LevelType> levelType = AccessTools.StaticFieldRefAccess<LevelType>(AccessTools.Field(typeof(DetPhysics), "levelTypeThisFrame"));

        [HarmonyPrefix]
        private static bool prefix(DetPhysics __instance) {
            if (!Features.optimizeGame.Value) return true;
            var type = Constants.leveltype;
            levelType() = type;
            var bodies = __instance.ropes.ropeBodies;
            for (var i = 0; i < bodies.Length; i++) {
                if (bodies[i].enabled) bodies[i].ropeMesh.UpdateMesh(bodies[i], type);
            }
            return false;
        }
    }
}
