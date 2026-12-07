using System;
using System.Runtime.CompilerServices;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace SuperBoplBattle;

public class TimerBar : MonoBehaviour {
    private const float gap = 14f;

    public RectTransform rootRect;
    public RectTransform rect;
    public RectTransform fill;
    public Image fillImage;
    public SpriteRenderer target;
    public Func<float> progress;
    public Func<bool> running;

    private void LateUpdate() {
        if (target == null || rootRect == null || !target.gameObject.activeInHierarchy || !running()) {
            Destroy(gameObject);
            return;
        }
        var done = Mathf.Clamp01(progress());
        var half = (1f - done) * 0.5f;
        fill.anchorMin = new Vector2(0.5f - half, 0f);
        fill.anchorMax = new Vector2(0.5f + half, 1f);
        fillImage.color = RollColors.at(1f - done);
        var camera = Camera.main;
        if (camera == null) return;
        var bounds = target.bounds;
        Vector2 screen = camera.WorldToScreenPoint(new Vector3(bounds.center.x, bounds.max.y, bounds.center.z));
        Vector2 local;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rootRect, screen, null, out local)) return;
        rect.anchoredPosition = local + new Vector2(0f, gap);
    }
}

public static class TimerBars {
    private const float width = 90f;
    private const float height = 12f;
    private const float border = 3f;

    private static readonly ConditionalWeakTable<MonoBehaviour, TimerBar> bars = new ConditionalWeakTable<MonoBehaviour, TimerBar>();
    private static GameObject root;

    private static bool ready() {
        if (root != null) return true;
        root = new GameObject("SuperBoplBattleTimers", typeof(Canvas), typeof(CanvasScaler));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 440;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        return true;
    }

    public static void show(MonoBehaviour owner, SpriteRenderer target, Func<float> progress, Func<bool> running) {
        if (!Features.displayTimers.Value || owner == null || target == null || !ready()) return;
        TimerBar old;
        if (bars.TryGetValue(owner, out old)) {
            bars.Remove(owner);
            if (old != null) UnityEngine.Object.Destroy(old.gameObject);
        }
        var holder = new GameObject("Timer", typeof(RectTransform), typeof(TimerBar));
        holder.transform.SetParent(root.transform, false);
        var rect = holder.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.sizeDelta = new Vector2(width + 2f * border, height + 2f * border);
        UiKit.fill(rect, Color.black, 8);
        var inside = UiKit.rect("Inside", rect);
        UiKit.stretch(inside, Vector2.zero, Vector2.one);
        inside.offsetMin = new Vector2(border, border);
        inside.offsetMax = new Vector2(-border, -border);
        var fill = UiKit.rect("Fill", inside);
        UiKit.stretch(fill, Vector2.zero, Vector2.one);
        var bar = holder.GetComponent<TimerBar>();
        bar.rootRect = root.GetComponent<RectTransform>();
        bar.rect = rect;
        bar.fill = fill;
        bar.fillImage = UiKit.fill(fill, Color.red, 6);
        bar.target = target;
        bar.progress = progress;
        bar.running = running;
        bars.Add(owner, bar);
    }

    public static float fraction(Fix elapsed, Fix total) {
        if (total <= Fix.Zero) return 1f;
        return (float)elapsed / (float)total;
    }
}

[HarmonyPatch(typeof(BounceBall), nameof(BounceBall.OnEnterAbility))]
public static class RockTimer {
    private static readonly AccessTools.FieldRef<BounceBall, Fix> elapsed = AccessTools.FieldRefAccess<BounceBall, Fix>("timeSinceActivation");
    private static readonly AccessTools.FieldRef<BounceBall, bool> exiting = AccessTools.FieldRefAccess<BounceBall, bool>("IsExiting");

    [HarmonyPostfix]
    private static void postfix(BounceBall __instance, SpriteRenderer ___spriteRen) {
        TimerBars.show(__instance, ___spriteRen, () => TimerBars.fraction(elapsed(__instance), __instance.maxDuration), () => __instance.isActiveAndEnabled && !exiting(__instance));
    }
}

[HarmonyPatch(typeof(CastSpell), nameof(CastSpell.OnEnterAbility))]
public static class TimeStopTimer {
    private static readonly AccessTools.FieldRef<CastSpell, Fix> elapsed = AccessTools.FieldRefAccess<CastSpell, Fix>("timeSinceActivation");
    private static readonly AccessTools.FieldRef<CastSpell, Fix> castTime = AccessTools.FieldRefAccess<CastSpell, Fix>("castTime");
    private static readonly AccessTools.FieldRef<CastSpell, bool> casting = AccessTools.FieldRefAccess<CastSpell, bool>("isCastingSpell");

    [HarmonyPostfix]
    private static void postfix(CastSpell __instance, GameObject ___spell, SpriteRenderer ___spriteRen) {
        if (___spell == null || ___spell.GetComponent<TimeStop>() == null) return;
        TimerBars.show(__instance, ___spriteRen, () => TimerBars.fraction(elapsed(__instance), castTime(__instance)), () => __instance.isActiveAndEnabled && !casting(__instance));
    }
}
