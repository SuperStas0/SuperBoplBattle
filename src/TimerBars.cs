using System;
using System.Collections.Generic;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace SuperBoplBattle;

public class TimerBar : MonoBehaviour {
    public object owner;
    public int player;
    public SpriteRenderer target;
    public Transform follow;
    public RectTransform rect;
    public RectTransform fill;
    public Image fillImage;
    public Func<float> progress;
    public Func<bool> shown;
    public Func<bool> running;
}

public class TimerLayout : MonoBehaviour {
    private void LateUpdate() {
        TimerBars.layout();
    }
}

public static class TimerBars {
    private const float width = 90f;
    private const float height = 10f;
    private const float spacing = 3f;
    private const float gap = 6f;
    private static readonly Color strokeColor = new Color(0f, 0f, 0f, 0.8f);

    private static readonly List<TimerBar> bars = new List<TimerBar>();
    private static readonly Dictionary<int, float> bottoms = new Dictionary<int, float>();
    private static readonly AccessTools.FieldRef<SlimeController, SpriteRenderer> slimeSprite = AccessTools.FieldRefAccess<SlimeController, SpriteRenderer>("spriteRen");
    private static GameObject root;
    private static RectTransform rootRect;

    private static bool ready() {
        if (root != null) return true;
        root = new GameObject("SuperBoplBattleTimers", typeof(Canvas), typeof(CanvasScaler), typeof(TimerLayout));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 440;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        rootRect = root.GetComponent<RectTransform>();
        return true;
    }

    public static SpriteRenderer slime(int playerId) {
        var item = ValueLabels.slime(playerId);
        return item == null ? null : slimeSprite(item);
    }

    public static void show(object owner, int player, SpriteRenderer target, Func<float> progress, Func<bool> shown, Func<bool> running) {
        show(owner, player, target, null, progress, shown, running);
    }

    public static void show(object owner, int player, SpriteRenderer target, Transform follow, Func<float> progress, Func<bool> shown, Func<bool> running) {
        if (!Features.displayTimers.Value || owner == null || !ready()) return;
        for (var i = bars.Count - 1; i >= 0; i--) {
            if (bars[i] == null || bars[i].owner != owner) continue;
            UnityEngine.Object.Destroy(bars[i].gameObject);
            bars.RemoveAt(i);
        }
        var holder = new GameObject("Timer", typeof(RectTransform), typeof(TimerBar));
        holder.transform.SetParent(root.transform, false);
        var rect = holder.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.sizeDelta = new Vector2(width, height);
        var fill = UiKit.rect("Fill", rect);
        UiKit.stretch(fill, Vector2.zero, Vector2.one);
        var bar = holder.GetComponent<TimerBar>();
        bar.owner = owner;
        bar.player = player;
        bar.target = target;
        bar.follow = follow;
        bar.rect = rect;
        bar.fill = fill;
        bar.fillImage = UiKit.fill(fill, Color.red, 5);
        var stroke = UiKit.outline(fill, "Stroke", strokeColor, 7, 2).rectTransform;
        UiKit.stretch(stroke, Vector2.zero, Vector2.one);
        stroke.offsetMin = new Vector2(-2f, -2f);
        stroke.offsetMax = new Vector2(2f, 2f);
        bar.progress = progress;
        bar.shown = shown;
        bar.running = running;
        holder.SetActive(false);
        bars.Add(bar);
    }

    public static bool bottom(int player, out float value) {
        return bottoms.TryGetValue(player, out value);
    }

    public static float fraction(Fix elapsed, Fix total) {
        if (total <= Fix.Zero) return 1f;
        return (float)elapsed / (float)total;
    }

    private static float radius(SpriteRenderer renderer) {
        if (renderer == null || renderer.sprite == null) return 0f;
        var extents = renderer.sprite.bounds.extents;
        var scale = renderer.transform.lossyScale;
        return Mathf.Max(extents.x * Mathf.Abs(scale.x), extents.y * Mathf.Abs(scale.y));
    }

    private static bool screenPoint(Camera camera, Vector2 position, out Vector2 local) {
        local = Vector2.zero;
        if (camera == null) return false;
        Vector2 screen = camera.WorldToScreenPoint(new Vector3(position.x, position.y, 0f));
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(rootRect, screen, null, out local);
    }

    private static bool covered(TimerBar bar) {
        if (bar.target == null) return false;
        var center = bar.target.bounds.center;
        return SmokeCover.covers(new Vector2(center.x, center.y), radius(bar.target));
    }

    private static void place(TimerBar bar, bool placed, float x, float y) {
        var visible = placed && bar.shown() && !covered(bar);
        if (bar.gameObject.activeSelf != visible) bar.gameObject.SetActive(visible);
        if (!visible) return;
        var half = (1f - Mathf.Clamp01(bar.progress())) * 0.5f;
        bar.fill.anchorMin = new Vector2(0.5f - half, 0f);
        bar.fill.anchorMax = new Vector2(0.5f + half, 1f);
        bar.fillImage.color = RollColors.at(half * 2f);
        bar.rect.anchoredPosition = new Vector2(x, y);
    }

    public static void layout() {
        bottoms.Clear();
        for (var i = bars.Count - 1; i >= 0; i--) {
            var bar = bars[i];
            if (bar == null) {
                bars.RemoveAt(i);
                continue;
            }
            if (bar.running()) continue;
            UnityEngine.Object.Destroy(bar.gameObject);
            bars.RemoveAt(i);
        }
        var canvas = WinnerTriangleCanvas.instance;
        var scores = canvas != null && canvas.charStatsList != null && canvas.charStatsList.isActiveAndEnabled;
        var camera = scores ? null : Camera.main;
        var handler = PlayerHandler.Get();
        var done = new HashSet<int>();
        foreach (var bar in bars) {
            if (bar.follow == null) continue;
            var local = Vector2.zero;
            var position = bar.follow.position;
            var placed = screenPoint(camera, new Vector2(position.x, position.y - radius(bar.target)), out local);
            place(bar, placed, local.x, local.y - gap);
        }
        foreach (var first in bars) {
            if (first.follow != null || done.Contains(first.player)) continue;
            done.Add(first.player);
            var player = handler == null ? null : handler.GetPlayer(first.player);
            var size = 0f;
            foreach (var bar in bars) {
                if (bar.follow == null && bar.player == first.player) size = Mathf.Max(size, radius(bar.target));
            }
            var placed = false;
            var local = Vector2.zero;
            if (player != null) {
                var position = player.Position;
                placed = screenPoint(camera, new Vector2((float)position.x, (float)position.y - size), out local);
            }
            var y = local.y - gap;
            foreach (var bar in bars) {
                if (bar.follow != null || bar.player != first.player) continue;
                place(bar, placed, local.x, y);
                if (bar.gameObject.activeSelf) y -= height + spacing;
            }
            if (placed && y < local.y - gap) bottoms[first.player] = y + spacing;
        }
    }
}

[HarmonyPatch(typeof(FlammableSmoke), "Awake")]
public static class SmokeCover {
    private const float hiddenShare = 0.95f;
    private const int samples = 11;
    private static readonly List<FlammableSmoke> clouds = new List<FlammableSmoke>();
    private static readonly List<Vector3> circles = new List<Vector3>();
    private static readonly AccessTools.FieldRef<FlammableSmoke, DPhysicsCircle> collider = AccessTools.FieldRefAccess<FlammableSmoke, DPhysicsCircle>("circleCollider");

    [HarmonyPostfix]
    private static void postfix(FlammableSmoke __instance) {
        clouds.Add(__instance);
    }

    public static bool covers(Vector2 center, float size) {
        clouds.RemoveAll(cloud => cloud == null || cloud.IsDestroyed);
        if (clouds.Count == 0 || size <= 0f) return false;
        circles.Clear();
        foreach (var cloud in clouds) {
            var circle = collider(cloud);
            if (circle == null || !cloud.isActiveAndEnabled) continue;
            var position = cloud.transform.position;
            var reach = (float)circle.radius;
            if (reach <= 0f || (new Vector2(position.x, position.y) - center).sqrMagnitude >= (reach + size) * (reach + size)) continue;
            circles.Add(new Vector3(position.x, position.y, reach));
        }
        if (circles.Count == 0) return false;
        var total = 0;
        var inside = 0;
        for (var i = 0; i < samples; i++) {
            for (var j = 0; j < samples; j++) {
                var offset = new Vector2(i * 2f / (samples - 1) - 1f, j * 2f / (samples - 1) - 1f);
                if (offset.sqrMagnitude > 1f) continue;
                var point = center + offset * size;
                total++;
                foreach (var circle in circles) {
                    if ((new Vector2(circle.x, circle.y) - point).sqrMagnitude > circle.z * circle.z) continue;
                    inside++;
                    break;
                }
            }
        }
        return inside >= total * hiddenShare;
    }
}

[HarmonyPatch(typeof(BounceBall), nameof(BounceBall.OnEnterAbility))]
public static class RockTimer {
    private static readonly AccessTools.FieldRef<BounceBall, Fix> elapsed = AccessTools.FieldRefAccess<BounceBall, Fix>("timeSinceActivation");
    private static readonly AccessTools.FieldRef<BounceBall, bool> exiting = AccessTools.FieldRefAccess<BounceBall, bool>("IsExiting");

    [HarmonyPostfix]
    private static void postfix(BounceBall __instance, SpriteRenderer ___spriteRen, Ability ___ability) {
        TimerBars.show(__instance, ___ability.GetPlayerInfo().playerId, ___spriteRen, () => TimerBars.fraction(elapsed(__instance), __instance.maxDuration), () => __instance.isActiveAndEnabled, () => __instance != null && !exiting(__instance));
    }
}

[HarmonyPatch(typeof(CastSpell), nameof(CastSpell.OnEnterAbility))]
public static class TimeStopCastTimer {
    private static readonly AccessTools.FieldRef<CastSpell, Fix> elapsed = AccessTools.FieldRefAccess<CastSpell, Fix>("timeSinceActivation");
    private static readonly AccessTools.FieldRef<CastSpell, Fix> castTime = AccessTools.FieldRefAccess<CastSpell, Fix>("castTime");
    private static readonly AccessTools.FieldRef<CastSpell, bool> casting = AccessTools.FieldRefAccess<CastSpell, bool>("isCastingSpell");

    [HarmonyPostfix]
    private static void postfix(CastSpell __instance, GameObject ___spell, SpriteRenderer ___spriteRen, Ability ___ability) {
        if (___spell == null || ___spell.GetComponent<TimeStop>() == null) return;
        TimerBars.show(__instance, ___ability.GetPlayerInfo().playerId, ___spriteRen, () => TimerBars.fraction(elapsed(__instance), castTime(__instance)), () => __instance.isActiveAndEnabled, () => __instance != null && !casting(__instance));
    }
}

[HarmonyPatch(typeof(TimeStop), nameof(TimeStop.SetPlayerId))]
public static class TimeStopTimer {
    private static readonly AccessTools.FieldRef<TimeStop, float> elapsed = AccessTools.FieldRefAccess<TimeStop, float>("secondsElapsed");
    private static readonly AccessTools.FieldRef<TimeStop, float> duration = AccessTools.FieldRefAccess<TimeStop, float>("duration");

    [HarmonyPostfix]
    private static void postfix(TimeStop __instance, int __0) {
        TimerBars.show(__instance, __0, TimerBars.slime(__0), () => duration(__instance) <= 0f ? 1f : elapsed(__instance) / duration(__instance), () => __instance.isActiveAndEnabled, () => __instance != null && elapsed(__instance) < duration(__instance));
    }
}

[HarmonyPatch(typeof(Grenade), "Init")]
public static class GrenadeTimer {
    private static readonly AccessTools.FieldRef<Grenade, bool> timed = AccessTools.FieldRefAccess<Grenade, bool>("timedExplosion");
    private static readonly AccessTools.FieldRef<Grenade, Fix> fuse = AccessTools.FieldRefAccess<Grenade, Fix>("detonationTime");
    private static readonly AccessTools.FieldRef<Grenade, Fix> left = AccessTools.FieldRefAccess<Grenade, Fix>("selfDestructDelay");

    [HarmonyPostfix]
    private static void postfix(Grenade __instance) {
        attach(__instance);
    }

    public static void attach(Grenade grenade) {
        if (!timed(grenade) || fuse(grenade) <= Fix.Zero) return;
        var sprite = grenade.GetComponentInChildren<SpriteRenderer>();
        var total = left(grenade);
        TimerBars.show(grenade, -1, sprite, grenade.transform, () => {
            total = Fix.Max(total, left(grenade));
            return 1f - TimerBars.fraction(left(grenade), total);
        }, () => grenade.isActiveAndEnabled, () => grenade != null && left(grenade) > Fix.Zero);
    }
}

[HarmonyPatch(typeof(ShootDuplicator), nameof(ShootDuplicator.DuplicateObject))]
public static class DuplicateTimers {
    [HarmonyPostfix]
    private static void postfix(GameObject __result) {
        if (__result == null) return;
        foreach (var grenade in __result.GetComponentsInChildren<Grenade>(true)) {
            GrenadeTimer.attach(grenade);
        }
    }
}

[HarmonyPatch(typeof(DetPhysics), nameof(DetPhysics.AddObjectToDeleteList))]
public static class LifespanTimer {
    private static readonly AccessTools.FieldRef<DetPhysics, List<DetPhysics.DatedMonoUpdatable>> dated = AccessTools.FieldRefAccess<DetPhysics, List<DetPhysics.DatedMonoUpdatable>>("duplicatedObjects");

    [HarmonyPostfix]
    private static void postfix(DetPhysics __instance, FixTransform go, int frames) {
        if (go == null || frames <= 0 || go.GetComponent<BounceBall>() == null) return;
        var sprite = go.GetComponent<SpriteRenderer>();
        TimerBars.show(go, -1, sprite, go.transform, () => 1f - left(__instance, go) / (float)frames, () => go.gameObject.activeInHierarchy, () => go != null && !go.IsDestroyed && left(__instance, go) >= 0);
    }

    private static int left(DetPhysics physics, FixTransform item) {
        if (physics == null) return -1;
        foreach (var entry in dated(physics)) {
            if (entry.obj == item) return entry.lifespanFrames;
        }
        return -1;
    }
}

[HarmonyPatch(typeof(Beam), nameof(Beam.OnEnterAbility))]
public static class BeamTimer {
    private const int firing = 1;
    private static readonly AccessTools.FieldRef<Beam, Fix> elapsed = AccessTools.FieldRefAccess<Beam, Fix>("timeSinceBeamStart");
    private static readonly AccessTools.FieldRef<Beam, bool> inAir = AccessTools.FieldRefAccess<Beam, bool>("inAir");
    private static readonly AccessTools.FieldRef<Beam, BeamState> state = AccessTools.FieldRefAccess<Beam, BeamState>("state");

    [HarmonyPostfix]
    private static void postfix(Beam __instance, SpriteRenderer ___spriteRen, Ability ___ability) {
        TimerBars.show(__instance, ___ability.GetPlayerInfo().playerId, ___spriteRen, () => TimerBars.fraction(elapsed(__instance), inAir(__instance) ? __instance.maxTimeAir : __instance.maxTime), () => __instance.isActiveAndEnabled && (int)state(__instance) == firing, () => __instance != null && (int)state(__instance) <= firing);
    }
}

[HarmonyPatch(typeof(MagnetGun), nameof(MagnetGun.OnEnterAbility))]
public static class MagnetTimer {
    private const int locked = 3;
    private static readonly AccessTools.FieldRef<MagnetGun, Fix> elapsed = AccessTools.FieldRefAccess<MagnetGun, Fix>("timeSpentPulling");
    private static readonly AccessTools.FieldRef<MagnetGun, MagnetGun.MagnetState> state = AccessTools.FieldRefAccess<MagnetGun, MagnetGun.MagnetState>("state");

    [HarmonyPostfix]
    private static void postfix(MagnetGun __instance, SpriteRenderer ___spriteRen, Ability ___ability) {
        TimerBars.show(__instance, ___ability.GetPlayerInfo().playerId, ___spriteRen, () => TimerBars.fraction(elapsed(__instance), total(__instance)), () => __instance.isActiveAndEnabled, () => __instance != null && (int)state(__instance) <= locked);
    }

    private static Fix total(MagnetGun gun) {
        MagnetHold.Rolled rolled;
        if (!MagnetHold.rolls.TryGetValue(gun, out rolled) || rolled.value == 1.0) return gun.maxPullDuration;
        return AbilityProperties.times(gun.maxPullDuration, rolled.value);
    }
}
