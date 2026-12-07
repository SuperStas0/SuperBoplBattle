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
        bar.rect = rect;
        bar.fill = fill;
        bar.fillImage = UiKit.fill(fill, Color.red, 5);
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
        foreach (var first in bars) {
            if (done.Contains(first.player)) continue;
            done.Add(first.player);
            var player = handler == null ? null : handler.GetPlayer(first.player);
            var size = 0f;
            foreach (var bar in bars) {
                if (bar.player == first.player) size = Mathf.Max(size, radius(bar.target));
            }
            var placed = false;
            var local = Vector2.zero;
            if (camera != null && player != null) {
                var position = player.Position;
                Vector2 screen = camera.WorldToScreenPoint(new Vector3((float)position.x, (float)position.y - size, 0f));
                placed = RectTransformUtility.ScreenPointToLocalPointInRectangle(rootRect, screen, null, out local);
            }
            var y = local.y - gap;
            foreach (var bar in bars) {
                if (bar.player != first.player) continue;
                var visible = placed && bar.shown();
                if (bar.gameObject.activeSelf != visible) bar.gameObject.SetActive(visible);
                if (!visible) continue;
                var half = (1f - Mathf.Clamp01(bar.progress())) * 0.5f;
                bar.fill.anchorMin = new Vector2(0.5f - half, 0f);
                bar.fill.anchorMax = new Vector2(0.5f + half, 1f);
                bar.fillImage.color = RollColors.at(half * 2f);
                bar.rect.anchoredPosition = new Vector2(local.x, y);
                y -= height + spacing;
            }
            if (placed && y < local.y - gap) bottoms[first.player] = y + spacing;
        }
    }
}

[HarmonyPatch(typeof(BounceBall), nameof(BounceBall.OnEnterAbility))]
public static class RockTimer {
    private static readonly AccessTools.FieldRef<BounceBall, Fix> elapsed = AccessTools.FieldRefAccess<BounceBall, Fix>("timeSinceActivation");
    private static readonly AccessTools.FieldRef<BounceBall, bool> exiting = AccessTools.FieldRefAccess<BounceBall, bool>("IsExiting");

    [HarmonyPostfix]
    private static void postfix(BounceBall __instance, SpriteRenderer ___spriteRen, Ability ___ability) {
        TimerBars.show(__instance, ___ability.GetPlayerInfo().playerId, ___spriteRen, () => TimerBars.fraction(elapsed(__instance), __instance.maxDuration), () => true, () => __instance != null && __instance.isActiveAndEnabled && !exiting(__instance));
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
        TimerBars.show(__instance, ___ability.GetPlayerInfo().playerId, ___spriteRen, () => TimerBars.fraction(elapsed(__instance), castTime(__instance)), () => true, () => __instance != null && __instance.isActiveAndEnabled && !casting(__instance));
    }
}

[HarmonyPatch(typeof(TimeStop), nameof(TimeStop.SetPlayerId))]
public static class TimeStopTimer {
    private static readonly AccessTools.FieldRef<TimeStop, float> elapsed = AccessTools.FieldRefAccess<TimeStop, float>("secondsElapsed");
    private static readonly AccessTools.FieldRef<TimeStop, float> duration = AccessTools.FieldRefAccess<TimeStop, float>("duration");

    [HarmonyPostfix]
    private static void postfix(TimeStop __instance, int __0) {
        TimerBars.show(__instance, __0, TimerBars.slime(__0), () => duration(__instance) <= 0f ? 1f : elapsed(__instance) / duration(__instance), () => true, () => __instance != null && __instance.isActiveAndEnabled && elapsed(__instance) < duration(__instance));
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
        TimerBars.show(__instance, ___ability.GetPlayerInfo().playerId, ___spriteRen, () => TimerBars.fraction(elapsed(__instance), inAir(__instance) ? __instance.maxTimeAir : __instance.maxTime), () => (int)state(__instance) == firing, () => __instance != null && __instance.isActiveAndEnabled && (int)state(__instance) <= firing);
    }
}
