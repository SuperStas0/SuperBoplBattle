using System.Collections.Generic;
using BoplFixedMath;
using HarmonyLib;
using Steamworks;
using Steamworks.Data;
using UnityEngine;

namespace SuperBoplBattle;

public static class GameOptimizations {
    private static readonly AccessTools.FieldRef<PlatformSlimeTrailCamera, Camera> slimeCamera = AccessTools.FieldRefAccess<PlatformSlimeTrailCamera, Camera>("slimeCamera");
    private static readonly List<Camera> slimeCameras = new List<Camera>();
    private static readonly HashSet<Camera> fresh = new HashSet<Camera>();
    private static readonly HashSet<Camera> skipped = new HashSet<Camera>();
    private static readonly List<Renderer> drawn = new List<Renderer>();

    public static void init() {
        Canvas.willRenderCanvases += skipEmptySlimeTrails;
    }

    private static void skipEmptySlimeTrails() {
        if (slimeCameras.Count == 0) return;
        slimeCameras.RemoveAll(camera => camera == null);
        fresh.RemoveWhere(camera => camera == null);
        skipped.RemoveWhere(camera => camera == null);
        if (!Features.optimizeGame.Value) {
            foreach (var camera in skipped) camera.enabled = true;
            skipped.Clear();
            return;
        }
        var layers = 0;
        foreach (var camera in slimeCameras) {
            layers |= camera.cullingMask;
        }
        drawn.Clear();
        foreach (var renderer in Object.FindObjectsOfType<Renderer>()) {
            if (renderer.enabled && (layers & (1 << renderer.gameObject.layer)) != 0) drawn.Add(renderer);
        }
        foreach (var camera in slimeCameras) {
            if (!camera.enabled && !skipped.Contains(camera)) continue;
            var draws = fresh.Remove(camera) || drawsAnything(camera);
            camera.enabled = draws;
            if (draws) skipped.Remove(camera);
            else skipped.Add(camera);
        }
    }

    private static bool drawsAnything(Camera camera) {
        var center = camera.transform.position;
        var height = camera.orthographicSize;
        var width = height * camera.aspect;
        var reach = Mathf.Sqrt(height * height + width * width);
        foreach (var renderer in drawn) {
            if ((camera.cullingMask & (1 << renderer.gameObject.layer)) == 0) continue;
            var bounds = renderer.bounds;
            if (bounds.min.x <= center.x + reach && bounds.max.x >= center.x - reach && bounds.min.y <= center.y + reach && bounds.max.y >= center.y - reach) return true;
        }
        return false;
    }

    [HarmonyPatch(typeof(PlatformSlimeTrailCamera), "Awake")]
    public static class SlimeTrailCamera {
        [HarmonyPostfix]
        private static void postfix(PlatformSlimeTrailCamera __instance) {
            var camera = slimeCamera(__instance);
            if (camera == null) return;
            camera.enabled = true;
            slimeCameras.Add(camera);
            fresh.Add(camera);
        }
    }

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

    [HarmonyPatch(typeof(Host), "renderDebugText")]
    public static class DebugText {
        [HarmonyPrefix]
        private static bool prefix(Host __instance) {
            if (!Features.optimizeGame.Value) return true;
            var text = __instance.DebugTextRenderer;
            return text != null && text.enabled && text.gameObject.activeInHierarchy;
        }
    }

    [HarmonyPatch(typeof(Client), nameof(Client.SendPacket))]
    public static class SendPacket {
        private static readonly AccessTools.FieldRef<Client, Connection> connection = AccessTools.FieldRefAccess<Client, Connection>("connection");

        [HarmonyPrefix]
        private static bool prefix(Client __instance, byte[] data, int ExtraInputDelayMillis, int ExtraRandomInputDelay, SendType sendType) {
            if (!Features.optimizeGame.Value || ExtraInputDelayMillis > 0 || ExtraRandomInputDelay > 0) return true;
            connection(__instance).SendMessage(data, sendType);
            return false;
        }
    }

    [HarmonyPatch(typeof(AbilityReadyIndicator), nameof(AbilityReadyIndicator.Update))]
    public static class ReadyIndicator {
        private static readonly AccessTools.FieldRef<AbilityReadyIndicator, float> seconds = AccessTools.FieldRefAccess<AbilityReadyIndicator, float>("SecondsSinceReset");
        private static readonly AccessTools.FieldRef<AbilityReadyIndicator, SpriteRenderer> sprite = AccessTools.FieldRefAccess<AbilityReadyIndicator, SpriteRenderer>("spriteRen");

        [HarmonyPrefix]
        private static bool prefix(AbilityReadyIndicator __instance) {
            if (!Features.optimizeGame.Value || seconds(__instance) < 10f) return true;
            var size = 0.7f + __instance.extraScale;
            var transform = __instance.transform;
            var scale = transform.localScale;
            if (scale.x != size || scale.y != size || scale.z != 1f) transform.localScale = new Vector3(size, size, 1f);
            var renderer = sprite(__instance);
            var color = renderer.color;
            if (color.r != 1f || color.g != 1f || color.b != 1f) {
                color.r = 1f;
                color.g = 1f;
                color.b = 1f;
                renderer.color = color;
            }
            seconds(__instance) += Time.deltaTime;
            return false;
        }
    }
}
